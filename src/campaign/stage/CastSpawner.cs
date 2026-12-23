using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Memory;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;
using UltimoRefugio.Vehicles;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>Crea en el mundo lo que el reparto pide: personajes, vehículos y objetos.</summary>
    internal sealed class CastSpawner
    {
        private const float ClearRadius = 3.5f, FreeBeyond = 60f, Personal = 1.2f, StepAside = 1.8f;
        private const int RetryMs = 500, FreedPerRetry = 3;

        private readonly Factions _factions;
        private readonly Fuel _fuel;
        private readonly SpotSettler _settler;
        // Cada motivo de fallo se apunta una sola vez por id.
        private readonly HashSet<string> _failed = new HashSet<string>();
        // Vehículos creados por la campaña: nunca se borran para hacer sitio.
        private readonly HashSet<int> _own = new HashSet<int>();

        public CastSpawner(Factions factions, Fuel fuel, SpotSettler settler)
        {
            _factions = factions;
            _fuel = fuel;
            _settler = settler;
        }

        public void Create(CastEntry entry)
        {
            // Sin sitio no se pide el modelo: esperar a que cargue en cada fotograma daría tirones.
            if (entry.IsActor && !Pools.PedRoom) { Failed(entry, "sin hueco"); return; }
            var model = new Model(entry.IsActor ? CastModels.Of(entry.Role.Value) : entry.Model);
            if (!model.IsValid) { Failed(entry, "modelo inválido"); return; }
            if (!model.Request(1500)) { Failed(entry, "el modelo no carga"); return; }
            if (entry.IsActor) CreateActor(entry, model);
            else if (entry.Seat == int.MinValue) CreateProp(entry, model);
            else CreateVehicle(entry, model);
            model.MarkAsNoLongerNeeded();
        }

        private void Failed(CastEntry entry, string why)
        {
            if (_failed.Add(entry.Id)) StuckLog.Trace($"campaña: no se crea {entry.Id}: {why}");
        }

        private void CreateActor(CastEntry entry, Model model)
        {
            if (!Pools.PedRoom) return;
            var at = Apart(CastDirector.Snap(_settler.Settle(entry.Position)));
            var ped = World.CreatePed(model, at, entry.Heading);
            if (ped == null || !ped.Exists()) { Failed(entry, "el juego no crea el personaje"); return; }
            Pools.AddPed();
            CastIdentity.Add(ped);
            ped.IsPersistent = true;
            ped.IsInvincible = true;
            ped.BlockPermanentEvents = true;
            ped.RelationshipGroup = Group(entry.Role.Value);
            // Al perro nadie lo ataca, igual que al compañero.
            if (entry.Role == Campaign.Role.Dog) new Companion.DogSafety(_factions).Apply(ped, true);
            Function.Call(Hash.SET_PED_CAN_BE_TARGETTED, ped, false);
            Function.Call(Hash.SET_PED_CAN_BE_DRAGGED_OUT, ped, false);
            if (entry.Role == Campaign.Role.Intruder)
            {
                Function.Call(Hash.APPLY_PED_DAMAGE_PACK, ped, "BigHitByVehicle", 0f, 1f);
                Function.Call(Hash.REQUEST_ANIM_SET, "move_m@drunk@verydrunk");
                Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, ped, "move_m@drunk@verydrunk", 0.4f);
            }
            GiveRoom(ped);
            if (entry.Role == Campaign.Role.Daniel || entry.Act == Act.Aim) ped.Weapons.Give(WeaponHash.Pistol, 100, true, true);
            entry.Entity = ped;
            entry.Dirty = true;
            Created(entry, ped);
        }

        // Dos personajes en el mismo punto salen superpuestos: se busca hueco al lado.
        private static Vector3 Apart(Vector3 at)
        {
            if (!Crowded(at)) return at;
            int interior = Indoors.At(at);
            var up = new Vector3(0f, 0f, 1f);
            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI / 4.0;
                var side = CastDirector.Snap(at + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * StepAside);
                if (Math.Abs(side.Z - at.Z) < 1f && Indoors.At(side) == interior && !Crowded(side)
                    && !World.Raycast(at + up, side + up, IntersectFlags.Map).DidHit) return side;
            }
            return at;
        }

        // En plano: la posición de un personaje está a media altura, no en sus pies.
        private static bool Crowded(Vector3 at) => World.GetNearbyPeds(at, 3f)
            .Any(p => p.Exists() && p.IsAlive && p.Position.DistanceTo2D(at) < Personal && Math.Abs(p.Position.Z - at.Z) < 2f);

        // La gente de Helix va con los guardias: si no, estos atacarían a los suyos.
        private RelationshipGroup Group(Role role)
        {
            switch (role)
            {
                case Campaign.Role.Intruder: return _factions.Infected;
                case Campaign.Role.Guard:
                case Campaign.Role.Scientist:
                case Campaign.Role.Patient:
                case Campaign.Role.Director: return _factions.Bandits;
                default: return _factions.Survivors;
            }
        }

        // Sin sala asignada, dentro de un interior podría no verse.
        private static void GiveRoom(Ped ped)
        {
            var player = Game.Player.Character;
            int interior = Indoors.At(ped.Position);
            if (interior == 0 || Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, player) != interior) return;
            if (Function.Call<int>(Hash.GET_ROOM_KEY_FROM_ENTITY, ped) != 0) return;
            Function.Call(Hash.FORCE_ROOM_FOR_ENTITY, ped, interior, Function.Call<int>(Hash.GET_ROOM_KEY_FROM_ENTITY, player));
        }

        private void CreateProp(CastEntry entry, Model model)
        {
            var prop = World.CreateProp(model, entry.Position, false, false);
            if (prop == null) return;
            // El portátil va sobre una mesa: no se baja al suelo.
            if (entry.Id != "terminal") Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, prop);
            prop.IsPositionFrozen = true;
            prop.Heading = entry.Heading;
            entry.Entity = prop;
        }

        private void CreateVehicle(CastEntry entry, Model model)
        {
            var at = CastDirector.Snap(entry.Position);
            foreach (var car in World.GetNearbyVehicles(at, ClearRadius))
                if (Expendable(car)) car.Delete();
            var vehicle = World.CreateVehicle(model, at + new Vector3(0f, 0f, 0.5f), entry.Heading);
            // El juego devuelve un vehículo vacío cuando rechaza la creación.
            if (vehicle == null || !vehicle.Exists())
            {
                FreeVehicles(FreedPerRetry);
                entry.NextTry = Game.GameTime + RetryMs;
                Failed(entry, $"el juego no crea el vehículo ({World.VehicleCount}/{World.VehicleCapacity}); se libera sitio");
                return;
            }
            Pools.AddVehicle();
            _own.Add(vehicle.Handle);
            vehicle.IsPersistent = true;
            vehicle.PlaceOnGround();
            MissionVehicle.Protect(vehicle);
            _fuel.Set(vehicle, 100f);
            entry.Entity = vehicle;
            entry.DriveDirty = true;
            Created(entry, vehicle);
        }

        // Coche que se puede quitar: nadie lo conduce, el jugador no lo ha movido y no es del reparto.
        private bool Expendable(Vehicle v)
        {
            if (!v.Exists() || v == Game.Player.Character.CurrentVehicle || _own.Contains(v.Handle)) return false;
            var driver = v.Driver;
            if (driver != null && driver.Exists() && driver.IsAlive) return false;
            return (v.Model.IsCar || v.Model.IsBike) && !MovedThings.Is(v);
        }

        // Fuera de la vista, de lejos a cerca; si no hay lejanos, vale cualquiera que no se vea.
        private void FreeVehicles(int count)
        {
            var from = Game.Player.Character.Position;
            var hidden = World.GetAllVehicles().Where(v => Expendable(v) && !v.IsOnScreen)
                .OrderByDescending(v => v.Position.DistanceTo(from)).ToList();
            var far = hidden.Where(v => v.Position.DistanceTo(from) > FreeBeyond).ToList();
            foreach (var car in (far.Count > 0 ? far : hidden).Take(count)) car.Delete();
        }

        private static void Created(CastEntry entry, Entity entity)
        {
            var asked = entry.Position;
            var used = entity.Position;
            StuckLog.Trace($"campaña: creado {entry.Id} pedido=({asked.X:0.0},{asked.Y:0.0},{asked.Z:0.0}) " +
                $"usado=({used.X:0.0},{used.Y:0.0},{used.Z:0.0}) interior={Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, entity)} " +
                $"sala={Function.Call<int>(Hash.GET_ROOM_KEY_FROM_ENTITY, entity)}");
        }
    }
}
