using System;
using System.Collections.Generic;
using GTA;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Sangre acumulada en la carrocería: sube con cada atropello y se mantiene (suciedad máxima al máximo de sangre).
    /// Se reaplica cada segundo porque la lluvia y los lavados del juego la quitarían.
    /// </summary>
    internal sealed class BloodOnCar
    {
        private const float PerKill = 4f, MaxBlood = 15f;
        private readonly Dictionary<int, float> _blood = new Dictionary<int, float>();
        private int _keepAt;

        public void Add(Vehicle vehicle, float speed)
        {
            _blood.TryGetValue(vehicle.Handle, out float level);
            level = Math.Min(MaxBlood, level + PerKill + speed / 5f);
            _blood[vehicle.Handle] = level;
            vehicle.DirtLevel = Math.Max(vehicle.DirtLevel, level);
        }

        public void Update()
        {
            int now = Game.GameTime;
            if (now < _keepAt) return;
            _keepAt = now + 1000;
            var gone = new List<int>();
            foreach (var pair in _blood)
            {
                var vehicle = Entity.FromHandle(pair.Key) as Vehicle;
                if (vehicle == null || !vehicle.Exists()) { gone.Add(pair.Key); continue; }
                if (vehicle.DirtLevel < pair.Value) vehicle.DirtLevel = pair.Value;
            }
            foreach (int handle in gone) _blood.Remove(handle);
        }
    }
}
