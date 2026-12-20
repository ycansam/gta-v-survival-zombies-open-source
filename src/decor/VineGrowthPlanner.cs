using System;
using System.Collections.Generic;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Decor
{
    /// <summary>Enredaderas (o arbustos altos si no hay Vine válido) en los muros de edificios señalados y en vallas y muros de calles Urban/Center.</summary>
    internal sealed class VineGrowthPlanner
    {
        private const float MinBushHeight = 1.7f;

        private readonly DecorModels _models;
        private bool _warned;

        public VineGrowthPlanner(DecorModels models) => _models = models;

        /// <summary>Nulo si la red de carreteras aún no está lista.</summary>
        public List<DecorSpot> PlanSite(BuildingSites.Site site, Random r, RoadClearance road)
        {
            var spots = new List<DecorSpot>();
            if (!road.Ready) return null;
            int wanted = Math.Min(r.Next(8, 15), DecorSettings.MaxPerBuilding);
            for (int i = 0; i < wanted; i++)
            {
                double angle = r.NextDouble() * Math.PI * 2;
                float distance = site.radio + 0.5f + (float)r.NextDouble() * 1.5f;
                float x = site.x + (float)(Math.Cos(angle) * distance), y = site.y + (float)(Math.Sin(angle) * distance);
                if (!road.Measure(x, y, out float d, out float z, out bool highway)) return null;
                if (d < RoadClearance.Half(highway) + 1.5f) continue;
                spots.Add(Make(x, y, z, r));
            }
            return spots;
        }

        /// <summary>Densidad baja a half+0.5..half+2 en avenidas Urban/Center.</summary>
        public List<DecorSpot> PlanCell(int cx, int cy, Random r, Budget budget, RoadClearance road)
        {
            var spots = new List<DecorSpot>();
            if (!budget.Avenue) return spots;
            if (!road.Ready) return null;
            float half = RoadClearance.Half(false);
            int wanted = r.Next(4, 9);
            for (int t = 0; t < wanted * 3 && spots.Count < wanted; t++)
            {
                PlanHelp.InCell(cx, cy, r, out float x, out float y);
                if (!road.Measure(x, y, out float d, out float z, out bool highway, out bool track) || highway || track) continue;
                if (d >= half + 0.5f && d <= half + 2f) spots.Add(Make(x, y, z, r));
            }
            return spots;
        }

        private DecorSpot Make(float x, float y, float z, Random r)
        {
            bool vine = _models.Has(DecorKind.Vine);
            if (!vine && !_warned)
            {
                _warned = true;
                StuckLog.Trace("decor: sin Vine valido");
            }
            var spot = PlanHelp.Spot(vine ? DecorKind.Vine : DecorKind.Bush, x, y, z, r, false);
            if (!vine) spot.MinHeight = MinBushHeight;
            return spot;
        }
    }
}
