using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Companion
{
    internal enum RidePhase { None, ToDoor, GetIn, Seated, GetOut }

    /// <summary>El perro sube y baja de los coches con animaciones. Si algo falla, el llamante lo oculta como antes.</summary>
    internal sealed class DogRide
    {
        private const float MaxStart = 25f, DoorReach = 1.4f, FastSpeed = 4f;
        private const int DictMs = 3000, ToDoorMs = 7000, GetInMs = 2500, GetOutMs = 1800, GotoEveryMs = 1500;
        private static readonly string RottweilerHash = "a_c_rottweiler";
        private readonly DogRideMotion _motion = new DogRideMotion();
        private DogSeatPlan _plan;
        private int _since, _gotoAt;

        public RidePhase Phase { get; private set; }

        public bool Active => Phase != RidePhase.None;

        public bool IsIn(Vehicle v) => _plan != null && v != null && _plan.Vehicle.Handle == v.Handle;

        /// <summary>Empieza a subir; falso si no se dan las condiciones (se queda oculto).</summary>
        public bool Start(Ped dog, Vehicle car)
        {
            if (dog.Model.Hash != Game.GenerateHash(RottweilerHash)) return Fallback("modelo sin animaciones");
            var plan = DogSeat.Plan(car);
            if (plan == null) return Fallback("vehículo no apto");
            if (!DogClips.Exists(plan.Dict)) return Fallback("diccionario inexistente");
            DogClips.Request(plan.Dict);
            _plan = plan;
            Phase = RidePhase.ToDoor;
            _since = Game.GameTime;
            _gotoAt = 0;
            Breadcrumb.Step("perro: viaje visible motivo ir a puerta");
            return true;
        }

        /// <summary>Avanza la subida y el viaje; falso si se ha cancelado (el llamante lo oculta).</summary>
        public bool Update(Ped dog, Ped player)
        {
            if (!Active) return false;
            if (!VehicleOk()) { Release(dog, player, "vehículo perdido"); return false; }
            var car = _plan.Vehicle;
            int now = Game.GameTime;
            switch (Phase)
            {
                case RidePhase.ToDoor:
                    DogClips.Request(_plan.Dict);
                    bool loaded = DogClips.Loaded(_plan.Dict);
                    var point = DogSeat.DoorPoint(_plan);
                    if (!loaded && now - _since > DictMs) return Cancel(dog, "diccionario no carga");
                    if (loaded)
                    {
                        // No llega a tiempo, el coche arranca o está lejos y fuera de vista: se sienta con un salto al asiento.
                        string why = car.Speed > FastSpeed ? "coche en marcha" : now - _since > ToDoorMs ? "no llega a la puerta"
                            : dog.Position.DistanceTo(point) > MaxStart && !DogTether.Seen(dog, player) ? "lejos y fuera de vista" : null;
                        if (why != null) { Breadcrumb.Step("perro: viaje visible motivo teletransporte al asiento (" + why + ")"); Board(dog, car); return true; }
                    }
                    if (loaded && dog.Position.DistanceTo(point) < DoorReach) BeginGetIn(dog, car);
                    else if (now >= _gotoAt)
                    {
                        _gotoAt = now + GotoEveryMs;
                        Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, dog, point.X, point.Y, point.Z, 3f, -1, 0.5f, 0, 0f);
                    }
                    return true;
                case RidePhase.GetIn:
                    if (car.Speed > FastSpeed || now - _since > GetInMs || now - _since > 400 && !DogClips.Playing(dog, _plan.Dict, "get_in")) Board(dog, car);
                    return true;
                case RidePhase.Seated:
                    DogVoice.Mute(dog);
                    _motion.Update(dog, car, _plan.Dict);
                    return true;
            }
            return true;
        }

        /// <summary>El jugador ha bajado: devuelve verdadero mientras el perro aún baja (animación).</summary>
        public bool Exit(Ped dog, Ped player)
        {
            if (!Active) return false;
            int now = Game.GameTime;
            if (Phase == RidePhase.Seated && VehicleOk() && _plan.Vehicle.Speed < FastSpeed)
            {
                Breadcrumb.Step("perro: get_out");
                OpenDoor();
                DogClips.Play(dog, _plan.Dict, "get_out", GetOutMs, false);
                Phase = RidePhase.GetOut;
                _since = now;
                return true;
            }
            if (Phase == RidePhase.GetOut && VehicleOk() && (now - _since < 600 || now - _since < GetOutMs && DogClips.Playing(dog, _plan.Dict, "get_out"))) return true;
            Release(dog, player, "bajada");
            return false;
        }

        /// <summary>Suelta al perro (también al borrarlo): desacopla y lo deja en el suelo.</summary>
        public void Release(Ped dog, Ped player, string why)
        {
            if (!Active) return;
            Breadcrumb.Step("perro: desacoplado (" + why + ")");
            var plan = _plan;
            bool carOk = VehicleOk();
            Phase = RidePhase.None;
            _plan = null;
            if (!dog.Exists()) return;
            DogVoice.Restore(dog);
            Function.Call(Hash.DETACH_ENTITY, dog, true, true);
            Function.Call(Hash.SET_ENTITY_COLLISION, dog, true, true);
            dog.Task.ClearAllImmediately();
            var spot = carOk ? World.GetSafeCoordForPed(DogSeat.ExitPoint(plan), false, 16) : Vector3.Zero;
            if (spot == Vector3.Zero && player != null && player.Exists())
                spot = World.GetSafeCoordForPed(Spawn.Around(player.Position, 1.5f, 2.5f), false, 16);
            if (spot != Vector3.Zero) dog.Position = spot;
            if (carOk && plan.Door >= 0) Function.Call(Hash.SET_VEHICLE_DOOR_SHUT, plan.Vehicle, plan.Door, false);
        }

        private void BeginGetIn(Ped dog, Vehicle car)
        {
            Breadcrumb.Step("perro: get_in");
            dog.Task.ClearAll();
            dog.Heading = (DogSeat.BonePosition(_plan) - dog.Position).ToHeading();
            OpenDoor();
            DogClips.Play(dog, _plan.Dict, "get_in", GetInMs, false);
            Phase = RidePhase.GetIn;
            _since = Game.GameTime;
        }

        private void Board(Ped dog, Vehicle car)
        {
            dog.Task.ClearAllImmediately();
            // Siempre visible y suelto al acoplarlo, aunque viniera de estar oculto.
            dog.IsVisible = true;
            dog.IsPositionFrozen = false;
            Function.Call(Hash.RESET_ENTITY_ALPHA, dog);
            Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, dog, car, _plan.SeatBone, _plan.Offset.X, _plan.Offset.Y, _plan.Offset.Z,
                0f, 0f, 0f, false, false, false, true, 2, true);
            Function.Call(Hash.SET_ENTITY_COLLISION, dog, false, false);
            if (_plan.Door >= 0) Function.Call(Hash.SET_VEHICLE_DOOR_SHUT, car, _plan.Door, false);
            DogVoice.Mute(dog);
            Function.Call(Hash.SET_ENTITY_HEADING, dog, car.Heading);
            DogClips.Play(dog, _plan.Dict, "sit", -1, true);
            _motion.Reset();
            Phase = RidePhase.Seated;
            Breadcrumb.Step("perro: acoplado");
        }

        private void OpenDoor()
        {
            if (_plan.Door >= 0) Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, _plan.Vehicle, _plan.Door, false, false);
        }

        private bool VehicleOk() => _plan != null && _plan.Vehicle.Exists() && !_plan.Vehicle.IsDead;

        private bool Cancel(Ped dog, string why)
        {
            Breadcrumb.Step("perro: viaje oculto motivo " + why);
            if (dog.Exists()) dog.Task.ClearAll();
            Phase = RidePhase.None;
            _plan = null;
            return false;
        }

        private static bool Fallback(string why)
        {
            Breadcrumb.Step("perro: viaje oculto motivo " + why);
            return false;
        }
    }
}
