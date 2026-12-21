using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Companion
{
    /// <summary>Crea, oculta, recoloca y borra el cuerpo del perro respetando el tope de personajes.</summary>
    internal sealed class DogSpawner
    {
        private const int RetryMs = 1500, CarryMs = 1000;
        private Model _breed = new Model("a_c_rottweiler");
        private readonly DogLook _look;
        private int _loadTries;
        private readonly DogSafety _safety;
        private const int MaxLoadTries = 8;
        private int _retryAt, _carryAt;

        public DogSpawner(DogSafety safety, DogLook look) { _safety = safety; _look = look; }

        public Ped Ped { get; private set; }

        public bool Hidden { get; private set; }

        public bool Alive => Ped != null && Ped.Exists() && !Ped.IsDead;

        /// <summary>Lo crea si falta y hay sitio en la reserva de personajes; si no, reintenta luego.</summary>
        public void Ensure(Ped player) => EnsureAt(player.Position, 2f, 4f);

        /// <summary>Igual que <see cref="Ensure"/>, pero lo crea a <paramref name="min"/>-<paramref name="max"/> m de un punto cualquiera.</summary>
        public void EnsureAt(Vector3 center, float min, float max)
        {
            if (Alive) return;
            if (Ped != null) Forget();
            if (Game.GameTime < _retryAt) return;
            _retryAt = Game.GameTime + RetryMs;
            if (!Pools.PedRoom) return;
            if (!_breed.IsValid || !_breed.IsLoaded && ++_loadTries > MaxLoadTries) { Fallback(); return; }
            if (!_breed.IsLoaded) { _breed.Request(); return; }
            var point = World.GetSafeCoordForPed(Spawn.Around(center, min, max), false, 16);
            if (point == Vector3.Zero) return;
            Breadcrumb.Step("perro: crear");
            var ped = World.CreatePed(_breed, point);
            if (ped == null) return;
            Pools.AddPed();
            Ped = ped;
            DogIdentity.Handle = ped.Handle;
            _safety.Apply(ped, true);
            _look.Apply(ped);
            Hidden = false;
        }

        /// <summary>El jugador sube a un vehículo: queda invisible e inmóvil (conserva su plaza de personaje).</summary>
        public void Hide()
        {
            Breadcrumb.Step("perro: ocultar");
            Ped.Task.ClearAllImmediately();
            Ped.IsVisible = false;
            Ped.IsPositionFrozen = true;
            Function.Call(Hash.SET_ENTITY_COLLISION, Ped, false, false);
            Hidden = true;
        }

        /// <summary>Mientras está oculto va con el jugador para no quedarse sin cargar.</summary>
        public void Carry(Ped player)
        {
            if (Game.GameTime < _carryAt) return;
            _carryAt = Game.GameTime + CarryMs;
            Ped.Position = player.Position;
        }

        /// <summary>Reaparece al lado del jugador.</summary>
        public void Show(Ped player)
        {
            Breadcrumb.Step("perro: reaparecer");
            var point = Near(player, 1.8f, 2.6f);
            Ped.IsPositionFrozen = false;
            Function.Call(Hash.SET_ENTITY_COLLISION, Ped, true, true);
            if (point != Vector3.Zero) Ped.Position = point;
            Ped.IsVisible = true;
            _look.Apply(Ped);
            Hidden = false;
        }

        /// <summary>Detrás del jugador y fuera de su vista; si no hay sitio, no se mueve.</summary>
        public bool TeleportBehind(Ped player, string cause)
        {
            for (int i = 0; i < 6; i++)
            {
                var point = World.GetSafeCoordForPed(Spawn.Around(player.Position, 10f, 16f), false, 16);
                if (point == Vector3.Zero || !Spawn.Unseen(point, player.Position, 8f, 45f)) continue;
                Breadcrumb.Step($"perro: teletransporte ({cause}, {Ped.Position.DistanceTo(player.Position):0} m)");
                Ped.Task.ClearAllImmediately();
                Ped.Position = point;
                Ped.Heading = (player.Position - point).ToHeading();
                return true;
            }
            return false;
        }

        /// <summary>Tecla de depuración del aspecto.</summary>
        public void PollLook() => _look.Poll(Alive ? Ped : null);

        // El rottweiler no es válido o no carga: se usa el pastor alemán.
        private void Fallback()
        {
            Breadcrumb.Step("perro: a_c_rottweiler no carga, uso a_c_shepherd");
            _breed.MarkAsNoLongerNeeded();
            _breed = new Model("a_c_shepherd");
            _loadTries = 0;
        }

        public void Delete()
        {
            if (Ped != null)
            {
                Breadcrumb.Step("perro: borrar");
                if (Ped.Exists()) Ped.Delete();
            }
            Forget();
            _breed.MarkAsNoLongerNeeded();
        }

        private void Forget()
        {
            Ped = null;
            Hidden = false;
            DogIdentity.Handle = 0;
        }

        private static Vector3 Near(Ped player, float min, float max) =>
            World.GetSafeCoordForPed(Spawn.Around(player.Position, min, max), false, 16);
    }
}
