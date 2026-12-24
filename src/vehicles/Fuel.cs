using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Resources;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Depósito de cada vehículo, garrafas y gasolineras.</summary>
    internal sealed class Fuel
    {
        private readonly Dictionary<int, float> _tanks = new Dictionary<int, float>();
        private readonly GasStations _stations = new GasStations();
        private readonly Inventory _inventory;

        public Fuel(Inventory inventory) => _inventory = inventory;

        public string SaveLine => _stations.SaveLine;

        public GasStations Stations => _stations;

        public void Restore(IEnumerable<string> entries) => _stations.Restore(entries);

        public void Mark() => _stations.ShowBlips();

        /// <summary>Nivel del vehículo que se conduce, o nulo si se va a pie.</summary>
        public float? Current(Ped player) =>
            player.CurrentVehicle is Vehicle v && Burns(v) ? Level(v) : (float?)null;

        public void Set(Vehicle vehicle, float level) => _tanks[vehicle.Handle] = level;

        /// <summary>Lo que se sabe de un depósito sin conducirlo; nulo si nunca se le puso nivel.</summary>
        public float? Known(Vehicle vehicle) => _tanks.TryGetValue(vehicle.Handle, out float level) ? level : (float?)null;

        public void UpdateEveryFrame(Ped player)
        {
            _stations.Update(player);
            var vehicle = player.CurrentVehicle;
            if (vehicle == null || !Burns(vehicle)) return;
            if (NeedsSettings.InfiniteFuel) _tanks[vehicle.Handle] = 100f;
            float level = Level(vehicle);
            if (vehicle.IsEngineRunning && !NeedsSettings.InfiniteFuel)
            {
                // Al ralentí gasta una quinta parte que a fondo.
                float load = 0.2f + 0.8f * vehicle.CurrentRPM;
                level = Math.Max(0f, level - Game.LastFrameTime * load * 100f / NeedsSettings.FullTankSeconds);
                _tanks[vehicle.Handle] = level;
            }
            if (level <= 0f) Function.Call(Hash.SET_VEHICLE_ENGINE_ON, vehicle, false, true, true);
        }

        public string Prompt(Ped player)
        {
            var vehicle = Nearby(player);
            if (vehicle == null)
            {
                var pumps = _stations.Near(player.Position, NeedsSettings.StationRadius);
                if (pumps == null) return null;
                return pumps.Stock >= NeedsSettings.CanAmount && _inventory.Slots.CanAdd(new Items.ItemStack(Items.ItemCatalog.Get("fuel_can"), 1))
                    ? $"Pulsa ~INPUT_CONTEXT~ para llenar un bidón ({(int)pumps.Stock} l en la gasolinera)" : null;
            }
            if (Level(vehicle) > 90f) return null;
            var station = _stations.Near(vehicle.Position, NeedsSettings.StationRadius);
            if (station != null)
                return station.Stock > 0f ? $"Pulsa ~INPUT_CONTEXT~ para repostar ({(int)station.Stock} l en la gasolinera)"
                    : "La gasolinera está vacía hasta la próxima reposición";
            return _inventory.Fuel > 0 ? "Pulsa ~INPUT_CONTEXT~ para usar una garrafa" : null;
        }

        public bool Refuel(Ped player, Search.SearchSession session)
        {
            if (Prompt(player) == null) return false;
            var vehicle = Nearby(player);
            if (vehicle == null) return FillCan(player);
            if (player.IsInVehicle()) return Pour(vehicle);
            // Desde fuera se llena manteniendo el botón: si se suelta, no se gasta nada.
            session.Begin(player, new Search.SearchRequest
            {
                Title = "Repostando", At = vehicle.Position, HoldMs = NeedsSettings.RefuelHoldMs,
                Held = () => Ui.InteractInput.Held,
                Valid = () => vehicle.Exists() && player.Position.DistanceTo(vehicle.Position) <= NeedsSettings.RefuelReach + 2f,
                Done = () => Pour(vehicle),
            });
            return true;
        }

        private bool Pour(Vehicle vehicle)
        {
            var station = _stations.Near(vehicle.Position, NeedsSettings.StationRadius);
            float amount;
            if (station != null)
            {
                amount = _stations.Take(station, Math.Min(NeedsSettings.StationAmount, 100f - Level(vehicle)));
                if (amount <= 0f) return false;
            }
            else if (_inventory.TakeFuel()) amount = NeedsSettings.CanAmount;
            else return false;
            _tanks[vehicle.Handle] = Math.Min(100f, Level(vehicle) + amount);
            UltimoRefugio.Ui.Notices.Info($"Depósito al {(int)_tanks[vehicle.Handle]} %.");
            return true;
        }

        public void Clear() => _stations.Clear();

        // Llena un bidón en el surtidor: sale de la existencia de esa gasolinera.
        private bool FillCan(Ped player)
        {
            var station = _stations.Near(player.Position, NeedsSettings.StationRadius);
            if (station == null || station.Stock < NeedsSettings.CanAmount) return false;
            if (!_inventory.Slots.TryAdd(new Items.ItemStack(Items.ItemCatalog.Get("fuel_can"), 1)))
            {
                UltimoRefugio.Ui.Notices.Fail("No te cabe otro bidón.");
                return false;
            }
            _stations.Take(station, NeedsSettings.CanAmount);
            UltimoRefugio.Ui.Notices.Good("Bidón lleno.");
            return true;
        }

        private static Vehicle Nearby(Ped player)
        {
            var vehicle = player.CurrentVehicle ?? World.GetClosestVehicle(player.Position, NeedsSettings.RefuelReach);
            return vehicle != null && vehicle.Exists() && Burns(vehicle) ? vehicle : null;
        }

        // Las bicicletas no llevan depósito.
        private static bool Burns(Vehicle vehicle) => !vehicle.Model.IsBicycle;

        private float Level(Vehicle vehicle)
        {
            if (!_tanks.TryGetValue(vehicle.Handle, out float level))
                _tanks[vehicle.Handle] = level = Spawn.Range(8f, 60f);
            return level;
        }
    }
}
