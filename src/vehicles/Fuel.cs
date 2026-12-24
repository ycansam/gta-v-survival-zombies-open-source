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
            var (offer, _, station) = Offer(player);
            switch (offer)
            {
                case RefuelOffer.Pump: return $"Pulsa ~INPUT_CONTEXT~ para repostar ({(int)station.Stock} l en la gasolinera)";
                case RefuelOffer.UseCan: return "Pulsa ~INPUT_CONTEXT~ para usar una garrafa";
                case RefuelOffer.FillCan: return $"Pulsa ~INPUT_CONTEXT~ para llenar un bidón ({(int)station.Stock} l en la gasolinera)";
                case RefuelOffer.EmptyStation: return "La gasolinera está vacía hasta la próxima reposición";
                default: return null;
            }
        }

        public bool Refuel(Ped player, Search.SearchSession session)
        {
            var (offer, vehicle, _) = Offer(player);
            if (offer == RefuelOffer.FillCan) return FillCan(player);
            if (offer != RefuelOffer.Pump && offer != RefuelOffer.UseCan) return false;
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

        private (RefuelOffer Offer, Vehicle Vehicle, GasStations.Station Station) Offer(Ped player)
        {
            var vehicle = Nearby(player);
            var station = _stations.Near(vehicle?.Position ?? player.Position, NeedsSettings.StationRadius);
            bool room = station != null && _inventory.Slots.CanAdd(new Items.ItemStack(Items.ItemCatalog.Get("fuel_can"), 1));
            var offer = RefuelChoice.Of(vehicle == null ? (float?)null : Level(vehicle), station?.Stock, _inventory.Fuel, room,
                NeedsSettings.CanBelow, NeedsSettings.CanAmount);
            return (offer, vehicle, station);
        }

        private bool Pour(Vehicle vehicle)
        {
            var station = _stations.Near(vehicle.Position, NeedsSettings.StationRadius);
            float amount;
            if (station != null && station.Stock > 0f)
            {
                amount = _stations.Take(station, Math.Min(NeedsSettings.StationAmount, 100f - Level(vehicle)));
                if (amount <= 0f) return false;
            }
            else if (Level(vehicle) < NeedsSettings.CanBelow && _inventory.TakeFuel()) amount = NeedsSettings.CanAmount;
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
