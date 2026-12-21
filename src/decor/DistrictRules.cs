using System.Collections.Generic;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Decor
{
    /// <summary>Cuánto decorado corresponde a cada distrito.</summary>
    internal struct Budget
    {
        public int Flora, Piles, Loose, Fences, PileChance, Growth, HighGrowth, Trees;
        public bool Park;
        public bool Wrecks;
        public bool Debris;
        /// <summary>Avenidas Urban/Center: autobuses abandonados y enredaderas en muros.</summary>
        public bool Avenue;
        /// <summary>Calles de ciudad: praderas continuas de hierba.</summary>
        public bool Meadow;
    }

    internal sealed class DistrictRules
    {
        private readonly Dictionary<(int, int), Budget> _cache = new Dictionary<(int, int), Budget>();

        public Budget For(Vector3 cellCenter)
        {
            var key = ((int)System.Math.Floor(cellCenter.X / DecorSettings.Cell), (int)System.Math.Floor(cellCenter.Y / DecorSettings.Cell));
            if (_cache.TryGetValue(key, out var cached)) return cached;
            var budget = Compute(cellCenter);
            _cache[key] = budget;
            return budget;
        }

        private static Budget Compute(Vector3 at)
        {
            var density = Zones.At(at);
            var b = new Budget { PileChance = 100 };
            switch (density)
            {
                case Density.Center: b.Flora = 90; b.Piles = 5; b.Loose = 8; b.Fences = 2; b.Wrecks = true; b.Growth = 80; b.Trees = 4; b.Avenue = true; b.HighGrowth = 4; b.Debris = true; break;
                case Density.Urban: b.Flora = 100; b.Piles = 4; b.Loose = 6; b.Fences = 2; b.Wrecks = true; b.Growth = 70; b.Trees = 6; b.Avenue = true; b.HighGrowth = 4; b.Debris = true; break;
                case Density.Town: b.Flora = 70; b.Piles = 3; b.Loose = 4; b.Wrecks = true; b.Growth = 55; b.Trees = 6; b.HighGrowth = 4; b.Debris = true; break;
                case Density.Road: b.Piles = 1; b.PileChance = 30; b.Loose = 2; b.Growth = 10; b.HighGrowth = 6; break;
                case Density.Highway: b.Growth = 4; b.HighGrowth = 4; break;
                case Density.Country: b.Flora = 30; b.Trees = 2; b.Growth = 6; b.HighGrowth = 4; break;
                case Density.Mountain: b.Flora = 40; b.Trees = 3; b.Growth = 6; b.HighGrowth = 4; break;
            }
            if (!UltimoRefugio.Diagnostics.Switches.On("campo_montana") && (density == Density.Country || density == Density.Mountain)) { b.Flora = 0; b.Trees = 0; b.Growth = 0; b.HighGrowth = 0; }
            bool city = density == Density.Center || density == Density.Urban || density == Density.Town;
            b.Meadow = UltimoRefugio.Diagnostics.Switches.On("campo_montana") ? city || density == Density.Country || density == Density.Mountain : city;
            if (city && ParkZones.Contains(at.X, at.Y, DecorSettings.Cell / 2f))
            {
                b.Park = true;
                b.Flora = 170;
                b.Trees = 8;
            }
            return b;
        }
    }
}
