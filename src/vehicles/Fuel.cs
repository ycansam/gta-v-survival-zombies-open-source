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
        private static readonly Vector3[] Stations =
        {
            new Vector3(-70f, -1761f, 29f), new Vector3(265f, -1261f, 29f), new Vector3(1181f, -330f, 69f),
            new Vector3(-525f, -1211f, 18f), new Vector3(-724f, -935f, 19f), new Vector3(-1437f, -277f, 46f),
            new Vector3(-2097f, -320f, 13f), new Vector3(2005f, 3774f, 32f), new Vector3(1687f, 4929f, 42f),
            new Vector3(1702f, 6418f, 32f),
        };

        private readonly Dictionary<int, float> _tanks = new Dictionary<int, float>();
        private readonly Dictionary<int, int> _emptyUntil = new Dictionary<int, int>();
        private readonly List<Blip> _blips = new List<Blip>();
        private readonly Inventory _inventory;

        public Fuel(Inventory inventory) => _inventory = inventory;

        /// <summary>Segundos que faltan para que cada gasolinera vuelva a tener.</summary>
        public string SaveLine => "stations=" + string.Join(",", _emptyUntil
            .Where(p => p.Value > Game.GameTime).Select(p => $"{p.Key}:{(p.Value - Game.GameTime) / 1000}"));

        public void Restore(IEnumerable<string> entries)
        {
            foreach (var parts in entries.Select(e => e.Split(':')))
                if (parts.Length == 2 && int.TryParse(parts[0], out int id) && int.TryParse(parts[1], out int seconds))
                    _emptyUntil[id] = Game.GameTime + seconds * 1000;
        }

        public void Mark()
        {
            foreach (var station in Stations)
            {
                var blip = World.CreateBlip(station);
                blip.Sprite = BlipSprite.JerryCan;
                blip.Name = "Gasolinera";
                blip.IsShortRange = true;
                _blips.Add(blip);
            }
        }

        /// <summary>Nivel del vehículo que se conduce, o nulo si se va a pie.</summary>
        public float? Current(Ped player) =>
            player.CurrentVehicle is Vehicle v && Burns(v) ? Level(v) : (float?)null;

        public void Set(Vehicle vehicle, float level) => _tanks[vehicle.Handle] = level;

        public void UpdateEveryFrame(Ped player)
        {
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
            if (vehicle == null || Level(vehicle) > 90f) return null;
            if (StationNear(vehicle) >= 0) return "Pulsa ~INPUT_CONTEXT~ para repostar en la gasolinera";
            return _inventory.Fuel > 0 ? "Pulsa ~INPUT_CONTEXT~ para usar una garrafa" : null;
        }

        public bool Refuel(Ped player)
        {
            if (Prompt(player) == null) return false;
            var vehicle = Nearby(player);
            int station = StationNear(vehicle);
            float amount = NeedsSettings.StationAmount;
            if (station >= 0) _emptyUntil[station] = Game.GameTime + NeedsSettings.StationCooldownMs;
            else if (_inventory.TakeFuel()) amount = NeedsSettings.CanAmount;
            else return false;
            _tanks[vehicle.Handle] = Math.Min(100f, Level(vehicle) + amount);
            GTA.UI.Notification.Show($"Depósito al {(int)_tanks[vehicle.Handle]} %.");
            return true;
        }

        public void Clear()
        {
            foreach (var blip in _blips) if (blip.Exists()) blip.Delete();
            _blips.Clear();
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

        private int StationNear(Vehicle vehicle)
        {
            for (int i = 0; i < Stations.Length; i++)
                if (Stations[i].DistanceTo2D(vehicle.Position) < NeedsSettings.StationRadius
                    && (!_emptyUntil.TryGetValue(i, out int until) || Game.GameTime >= until)) return i;
            return -1;
        }
    }
}
