using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Events.Bandits.Census;
using UltimoRefugio.Memory;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events.Bandits
{
    /// <summary>
    /// Da y quita cuerpo a los grupos del censo según se acerca o se aleja el jugador. Lejos, un grupo es solo
    /// un apunte que conserva cuántos quedan y por dónde iba.
    /// </summary>
    internal sealed class BanditPopulation
    {
        private const int CheckMs = 1000, RetryMs = 5000;
        private const float SnapMax = 200f, CarsStay = 100f;

        private readonly BanditCensus _census;
        private readonly BanditSpawner _spawner;
        private int _nextCheck;

        public BanditPopulation(BanditCensus census, BanditSpawner spawner)
        {
            _census = census;
            _spawner = spawner;
        }

        public void Update(Ped player, List<Encounter> active)
        {
            Ensure(player);
            Sync(active);
            if (Game.GameTime < _nextCheck) return;
            _nextCheck = Game.GameTime + CheckMs;
            var at = player.Position;
            _census.Refill(Game.GameTime, at.X, at.Y);
            var waiting = _census.Groups.Where(g => !g.Live && Game.GameTime >= g.NotBefore)
                .Select(g => (Group: g, Distance: at.DistanceTo2D(new Vector3(g.X, g.Y, g.Z))))
                .Where(g => g.Distance <= BanditSettings.MaterializeRadius)
                .OrderBy(g => g.Distance).ToList();
            // Uno por vuelta: nunca varios grupos en el mismo fotograma.
            foreach (var (group, _) in waiting)
                if (Materialize(player, group, active)) break;
        }

        /// <summary>Partida sin censo (nueva o antigua): se reparte alrededor de donde está el jugador, no encima.</summary>
        public void Ensure(Ped player)
        {
            if (_census.Ready) return;
            _census.Populate(player.Position.X, player.Position.Y);
            StuckLog.Trace($"bandidos: censo repartido, {_census.Total} en {_census.Groups.Count} grupos");
        }

        /// <summary>Lleva al censo cuántos quedan y por dónde van los grupos con cuerpo.</summary>
        public void Sync(IEnumerable<Encounter> active)
        {
            foreach (var group in active.Where(e => e.Entry != null))
            {
                var entry = group.Entry;
                var alive = group.Alive.ToList();
                if (alive.Count > 0)
                {
                    var at = alive[0].Position;
                    entry.X = at.X;
                    entry.Y = at.Y;
                    entry.Z = at.Z;
                    entry.Heading = alive[0].Heading;
                    entry.Leader = group.Crew[0].Exists() && !group.Crew[0].IsDead;
                    entry.Cars = Math.Min(Kept(group, alive).Count, entry.Cars);
                }
                _census.Report(entry, alive.Count + group.Missing);
            }
        }

        /// <summary>El grupo ha quedado atrás o ha caído entero: pierde el cuerpo. Los muertos quedan como restos.</summary>
        public void Retire(Encounter group)
        {
            var alive = group.Alive.ToList();
            Sync(new[] { group });
            group.Entry.Live = false;
            group.Entry.NotBefore = Game.GameTime + RetryMs;
            group.Stow(Kept(group, alive));
        }

        // Los coches que el grupo se lleva consigo: enteros, con ellos y no del jugador.
        private static List<Vehicle> Kept(Encounter group, List<Ped> alive)
        {
            var player = Game.Player.Character;
            return alive.Count == 0 ? new List<Vehicle>() : group.Vehicles.Where(car => car.Exists() && car.IsDriveable
                && car != player.CurrentVehicle && car != player.LastVehicle && !MovedThings.Is(car)
                && alive.Any(p => p.Position.DistanceTo(car.Position) < CarsStay)).ToList();
        }

        private bool Materialize(Ped player, BanditGroupEntry entry, List<Encounter> active)
        {
            var saved = new Vector3(entry.X, entry.Y, entry.Z);
            entry.NotBefore = Game.GameTime + CheckMs;
            if (SafeZones.Scene == null && SafeZones.Contains(saved))
            {
                _census.Relocate(entry, player.Position.X, player.Position.Y);
                return false;
            }
            if (!Pools.PedRoom || !Spawn.Road(saved, out var road, out float heading) || road.DistanceTo2D(saved) > SnapMax) return false;
            bool visible = Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, road.X, road.Y, road.Z + 1f, 3f);
            var bandits = active.Where(e => e.Entry != null).ToList();
            if (!Materialization.Allowed(road.DistanceTo(player.Position), visible, bandits.Count)) return false;
            int room = BanditSettings.MaxBanditPeds - bandits.Sum(e => e.Alive.Count() + e.Pending);
            if (room < Math.Min(entry.Size, BanditSettings.GroupMin)) return false;
            int cars = BanditSettings.MaxBanditVehicles - bandits.Sum(e => e.Vehicles.Count);
            var group = _spawner.Create(player, road, heading, entry, Math.Min(entry.Size, room), cars);
            if (group == null)
            {
                entry.NotBefore = Game.GameTime + RetryMs;
                return false;
            }
            Attach(group, entry);
            entry.X = road.X;
            entry.Y = road.Y;
            entry.Z = road.Z;
            active.Add(group);
            return true;
        }

        /// <summary>Une un grupo con cuerpo con su apunte; los que no hayan llegado a crearse no cuentan como muertos.</summary>
        public static void Attach(Encounter group, BanditGroupEntry entry)
        {
            entry.Live = true;
            group.Entry = entry;
            group.ForgetRadius = BanditSettings.DematerializeRadius;
            group.Unborn = Math.Max(0, entry.Size - group.Crew.Count - group.Pending);
        }
    }
}
