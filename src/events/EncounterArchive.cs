using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using UltimoRefugio.Saves.Roster;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Events
{
    /// <summary>Guarda bandidos y supervivientes de paso y los repone donde estaban.</summary>
    internal sealed partial class Encounters
    {
        private List<GroupRecord> _restoring = new List<GroupRecord>();

        public string SaveLine => GroupRecord.Line("encounters", _active.Where(e => e.Alive.Any()).Select(Capture).Concat(_restoring));

        public string NextLine => "encnext=" + (_next == 0 ? 0 : Math.Max(0, _next - Game.GameTime));

        public void Restore(IEnumerable<string> entries, int next)
        {
            _restoring = GroupRecord.List(entries).Where(g => g.Head.Length == 6 && g.Actors.Count > 0).ToList();
            // Tras cargar, ningún grupo nuevo encima de los repuestos.
            _next = Game.GameTime + Math.Max(next, FirstMs);
        }

        /// <summary>Con el suelo ya cargado.</summary>
        public void PutBack(Ped player)
        {
            if (_restoring.Count == 0) return;
            foreach (var record in _restoring.ToList())
            {
                _restoring.Remove(record);
                var encounter = Rebuild(player, record);
                if (encounter != null) _active.Add(encounter);
                Diagnostics.StuckLog.Trace($"encuentros: repuesto {record.Head[0]} con {encounter?.Crew.Count ?? 0}/{record.Actors.Count} y {encounter?.Vehicles.Count ?? 0}/{record.Vehicles.Count} vehículos");
            }
        }

        private int GroupOf(Ped ped) => ped.RelationshipGroup == _factions.Bandits ? 1 : ped.RelationshipGroup == _factions.Hostiles ? 2 : 0;

        private GroupRecord Capture(Encounter e)
        {
            var record = new GroupRecord(e.Name, e.Hostile ? "1" : "0", e.Rarity.ToString(), e.Patrol ? "1" : "0",
                e.OnFoot ? "1" : "0", ((int)e.Colour).ToString());
            var cars = e.Vehicles.Where(v => v.Exists()).ToList();
            record.Vehicles.AddRange(cars.Select(Actors.Capture));
            foreach (var ped in e.Alive)
            {
                var actor = Actors.Capture(ped);
                actor.Group = GroupOf(ped);
                actor.Car = -1;
                if (ped.IsInVehicle())
                {
                    actor.Car = cars.FindIndex(c => ped.IsInVehicle(c));
                    actor.Seat = (int)ped.SeatIndex;
                }
                record.Actors.Add(actor);
            }
            return record;
        }

        private Encounter Rebuild(Ped player, GroupRecord record)
        {
            var h = record.Head;
            bool hostile = h[1] == "1", patrol = h[3] == "1", onFoot = h[4] == "1";
            var cars = record.Vehicles.Select(Actors.Create).ToList();
            var crew = new List<Ped>();
            var seated = new List<(Ped Ped, Vehicle Car, int Seat)>();
            foreach (var actor in record.Actors)
            {
                var ped = Actors.Create(actor);
                if (ped == null) continue;
                ped.RelationshipGroup = actor.Group == 1 ? _factions.Bandits : actor.Group == 2 ? _factions.Hostiles : _factions.Survivors;
                if (actor.Weapon != (uint)WeaponHash.Unarmed) Arsenal.Give(ped, (WeaponHash)actor.Weapon, 250, true);
                Function.Call(Hash.SET_PED_ACCURACY, ped, actor.Accuracy);
                Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
                if (actor.Group != 0)
                {
                    Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
                    Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 2, true);
                }
                else Function.Call(Hash.SET_CAN_ATTACK_FRIENDLY, ped, true, false);
                var car = actor.Car >= 0 && actor.Car < cars.Count ? cars[actor.Car] : null;
                if (car != null)
                {
                    ped.SetIntoVehicle(car, (VehicleSeat)actor.Seat);
                    seated.Add((ped, car, actor.Seat));
                }
                crew.Add(ped);
            }
            var built = cars.Where(c => c != null).ToList();
            if (crew.Count == 0)
            {
                foreach (var car in built) car.Delete();
                return null;
            }
            var encounter = new Encounter(hostile, crew, built.Count > 0 ? built[0] : null, (BlipColor)Field.Int(h[5]), h[0])
            {
                Rarity = Field.Int(h[2]), Patrol = patrol, OnFoot = onFoot,
            };
            encounter.Vehicles.AddRange(built.Skip(1));
            foreach (var (ped, car, seat) in seated.Where(s => s.Seat == -1))
            {
                if (hostile && !patrol) Function.Call(Hash.TASK_VEHICLE_CHASE, ped, player);
                else Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, ped, car, 18f, 786603);
            }
            foreach (var ped in crew.Where(p => !p.IsInVehicle()))
            {
                if (hostile && !patrol) ped.Task.FightAgainst(player);
                else ped.Task.GuardCurrentPosition();
            }
            return encounter;
        }
    }
}
