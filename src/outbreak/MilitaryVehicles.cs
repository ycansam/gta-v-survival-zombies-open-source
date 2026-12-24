using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;

namespace UltimoRefugio.Scenario
{
    /// <summary>Flota aparcada en cada puesto militar; nunca se crea encima del jugador.</summary>
    internal sealed class MilitaryVehicles
    {
        private const float GroundRadius = 11f, AirRadius = 34f;
        private readonly Dictionary<int, List<Vehicle>> _parked = new Dictionary<int, List<Vehicle>>();
        // Plaza de cada vehículo: si el jugador se lo lleva, ahí no vuelve a salir.
        private readonly Dictionary<int, Vector3> _origin = new Dictionary<int, Vector3>();
        private readonly List<(int Site, string Model, Vector3 Spot)> _pending = new List<(int, string, Vector3)>();

        public void Park(int site, Outpost outpost, Vector3 center)
        {
            // La misma base tiene siempre los mismos vehículos.
            var random = new Random(outpost.Name.Sum(c => c));
            var chosen = FleetSettings.Models(outpost.Tier).OrderBy(_ => random.Next())
                .Take(FleetSettings.Count(outpost.Tier)).ToList();
            float radius = outpost.Tier == Tier.Aerodromo ? AirRadius : GroundRadius;
            for (int i = 0; i < chosen.Count; i++)
            {
                double angle = i * Math.PI * 2 / chosen.Count + 0.4;
                var offset = new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * radius;
                _pending.Add((site, chosen[i], center + offset));
            }
        }

        public bool Owns(Vehicle vehicle) => _parked.Values.Any(l => l.Any(v => v.Handle == vehicle.Handle));

        /// <summary>Cuántos faltan por crear cerca del punto dado.</summary>
        public int Pending(Vector3 around) => _pending.Count(p => p.Spot.DistanceTo2D(around) < 150f);

        /// <summary>Los que el jugador se ha llevado o ya recuerda el mundo gastan su plaza.</summary>
        public void Reconcile(Ped player)
        {
            foreach (var list in _parked.Values)
                foreach (var taken in list.Where(v => v.Exists() && (v == player.CurrentVehicle || Memory.MovedThings.Is(v))).ToList())
                {
                    if (_origin.TryGetValue(taken.Handle, out var spot)) ScenicCars.Spend(spot);
                    list.Remove(taken);
                }
        }

        /// <summary>Crea los que ya tienen suelo cargado; el resto espera.</summary>
        public void Update(Ped player, bool loading)
        {
            // Con la pantalla en negro se puede apurar más: nadie lo ve aparecer.
            float keepAway = loading ? 8f : 30f;
            Reconcile(player);
            // Destruido: su plaza queda gastada y no sale otro nuevo al cargar.
            foreach (var list in _parked.Values)
                foreach (var wreck in list.Where(v => v.Exists() && v.IsDead).ToList())
                {
                    if (_origin.TryGetValue(wreck.Handle, out var spot)) ScenicCars.Spend(spot);
                    list.Remove(wreck);
                    Spawning.Leftovers.Disown(wreck);
                }
            foreach (var wanted in _pending.ToList())
            {
                if (ScenicCars.IsSpent(wanted.Spot) || Memory.MovedThings.Claimed(wanted.Spot)) { _pending.Remove(wanted); continue; }
                if (wanted.Spot.DistanceTo2D(player.Position) < keepAway) continue;
                float ground = World.GetGroundHeight(wanted.Spot + new Vector3(0f, 0f, 3f));
                if (ground == 0f) continue;
                var model = new Model(wanted.Model);
                if (model.IsValid && !model.Request(1500)) continue;
                _pending.Remove(wanted);
                if (!model.IsValid) continue;
                var vehicle = World.CreateVehicle(model, new Vector3(wanted.Spot.X, wanted.Spot.Y, ground + 0.5f));
                model.MarkAsNoLongerNeeded();
                if (vehicle == null || !vehicle.Exists()) continue;
                vehicle.IsPersistent = true;
                vehicle.PlaceOnGround();
                if (!_parked.TryGetValue(wanted.Site, out var list)) _parked[wanted.Site] = list = new List<Vehicle>();
                list.Add(vehicle);
                _origin[vehicle.Handle] = wanted.Spot;
            }
        }

        public void Remove(int site)
        {
            _pending.RemoveAll(p => p.Site == site);
            if (!_parked.TryGetValue(site, out var vehicles)) return;
            var current = Game.Player.Character.CurrentVehicle;
            foreach (var vehicle in vehicles.Where(v => v.Exists()))
            {
                if (vehicle == current) vehicle.MarkAsNoLongerNeeded();
                else if (!Memory.MovedThings.Is(vehicle)) vehicle.Delete();
            }
            _parked.Remove(site);
        }
    }
}
