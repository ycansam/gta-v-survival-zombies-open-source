using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Events.Bandits;
using UltimoRefugio.Events.Bandits.Census;
using UltimoRefugio.Infected;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

using UltimoRefugio.Config;

namespace UltimoRefugio.Events
{
    /// <summary>Los grupos sueltos con cuerpo: supervivientes de paso, que aparecen cada tanto, y los bandidos del censo que quedan cerca.</summary>
    internal sealed partial class Encounters
    {
        private static bool Smart => Switches.On(BanditSettings.Switch);
        private const int MaxSurvivorGroups = 3, MinMs = 150000, MaxMs = 300000, FirstMs = 40000;

        private readonly List<Encounter> _active = new List<Encounter>();
        private readonly Factions _factions;
        private readonly NoiseSense _noise;
        private readonly BanditCensus _census;
        private readonly BanditPopulation _bandits;
        private int _next;

        public Encounters(Factions factions, NoiseSense noise)
        {
            _factions = factions;
            _noise = noise;
            _census = new BanditCensus(BanditSites.All, new System.Random(), site => DangerBonus(new Vector3(site.X, site.Y, site.Z)));
            _bandits = new BanditPopulation(_census, new BanditSpawner(factions));
        }

        /// <summary>Para que los infectados también vayan a por ellos.</summary>
        public IEnumerable<Ped> People => _active.SelectMany(e => e.Alive);

        public void Update(Ped player, System.Func<List<Vector3>> infected = null)
        {
            List<Vector3> cached = null;
            System.Func<List<Vector3>> threats = () => cached ?? (cached = infected != null ? infected() : new List<Vector3>());
            foreach (var encounter in _active.ToList())
            {
                if (!encounter.Hostile && encounter.Alive.Any(p => HurtByPlayer(p, player)))
                    encounter.Turn(_factions.Hostiles, player);
                if (Smart && encounter.Hostile)
                {
                    if (encounter.Brain == null) encounter.Brain = new BanditBrain(encounter);
                    encounter.Brain.Update(player, threats);
                }
                encounter.Update(player);
                foreach (var shooter in encounter.Alive.Where(p => p.IsShooting))
                    _noise.Emit(shooter.Position, NoiseSettings.Gunfire);
                if (!encounter.IsOver(player)) continue;
                if (encounter.Entry != null) _bandits.Retire(encounter);
                else encounter.End(false);
                _active.Remove(encounter);
            }
            _bandits.Update(player, _active);
            if (_next == 0) _next = Game.GameTime + FirstMs;
            if (Game.GameTime < _next || _active.Count(e => e.Entry == null) >= MaxSurvivorGroups) return;
            var created = Create(player);
            // Si no había sitio se reintenta enseguida.
            _next = Game.GameTime + (created == null ? 5000 : Spawn.Next(MinMs, MaxMs));
            if (created != null) _active.Add(created);
        }

        public void Clear()
        {
            foreach (var encounter in _active) encounter.End(true);
            _active.Clear();
            _census.Clear();
            _restoring.Clear();
            _next = 0;
        }

        private Encounter Create(Ped player)
        {
            if (!Pools.PedRoom) return null;
            if (!Spawn.Road(Spawn.Around(player.Position, 160f, 240f), out var road, out float heading)) return null;
            if (!Spawn.Unseen(road, player.Position, 140f, 220f)) return null;
            return Spawn.Next(0, 2) == 0 ? Convoy(road, heading) : Cornered(road);
        }

        private Encounter Convoy(Vector3 road, float heading)
        {
            var models = new[] { VehicleHash.Sandking, VehicleHash.RancherXL, VehicleHash.Bodhi2 };
            var car = Car(models[Spawn.Next(0, models.Length)], road, heading);
            if (car == null) return null;
            var crew = Seated(car, Spawn.Next(2, 4), () => Survivor(road));
            if (crew.Count == 0) return Discard(car);
            Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, crew[0], car, 18f, 786603);
            UltimoRefugio.Ui.Notices.Info("Se oye un motor: hay supervivientes en la carretera.");
            return new Encounter(false, crew, car, BlipColor.Blue, "Supervivientes en coche");
        }

        private Encounter Cornered(Vector3 road)
        {
            var crew = Group(road, 2, Survivor);
            if (crew.Count == 0) return null;
            foreach (var ped in crew) ped.Task.GuardCurrentPosition();
            _noise.Emit(road, NoiseSettings.Gunfire);
            UltimoRefugio.Ui.Notices.Info("Disparos: unos supervivientes están acorralados.");
            return new Encounter(false, crew, null, BlipColor.Blue, "Supervivientes acorralados");
        }

        /// <summary>Más bandidos donde más peligro hay (cupo de infectados de la zona).</summary>
        private static int DangerBonus(Vector3 at)
        {
            int quota = Scenario.Zones.Quota(at);
            return quota >= BanditSettings.QuotaHigh ? BanditSettings.DangerBonusHigh
                : quota >= BanditSettings.QuotaMid ? BanditSettings.DangerBonusMid : 0;
        }

        private Ped Survivor(Vector3 point)
        {
            var ped = World.CreateRandomPed(point);
            if (ped == null) return null;
            Prepare(ped, _factions.Survivors, WeaponHash.Unarmed, 40);
            Arsenal.Civilian(ped, true);
            Function.Call(Hash.SET_CAN_ATTACK_FRIENDLY, ped, true, false);
            return ped;
        }

        private static void Prepare(Ped ped, RelationshipGroup group, WeaponHash weapon, int accuracy)
        {
            ped.IsPersistent = true;
            ped.RelationshipGroup = group;
            Arsenal.Give(ped, weapon, 200, true);
            Function.Call(Hash.SET_PED_ACCURACY, ped, accuracy);
            Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 2, true);
        }

        private static List<Ped> Group(Vector3 around, int size, System.Func<Vector3, Ped> create)
        {
            var crew = new List<Ped>();
            for (int i = 0; i < size; i++)
            {
                var point = World.GetSafeCoordForPed(Spawn.Around(around, 1f, 8f), false, 16);
                var ped = point == Vector3.Zero ? null : create(point);
                if (ped != null) crew.Add(ped);
            }
            return crew;
        }

        private static List<Ped> Seated(Vehicle car, int size, System.Func<Ped> create)
        {
            var crew = new List<Ped>();
            for (int i = 0; i < size; i++)
            {
                var ped = create();
                if (ped == null) continue;
                // El primero siempre al volante.
                ped.SetIntoVehicle(car, (VehicleSeat)(crew.Count - 1));
                crew.Add(ped);
            }
            return crew;
        }

        private static Vehicle Car(VehicleHash hash, Vector3 road, float heading)
        {
            var model = new Model(hash);
            if (!model.Request(500)) return null;
            var car = World.CreateVehicle(model, road, heading);
            model.MarkAsNoLongerNeeded();
            if (car == null || !car.Exists()) return null;
            car.IsPersistent = true;
            car.PlaceOnGround();
            return car;
        }

        private static Encounter Discard(Vehicle car)
        {
            car.Delete();
            return null;
        }

        private static bool HurtByPlayer(Ped ped, Ped player) =>
            Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, ped, player, true);
    }
}
