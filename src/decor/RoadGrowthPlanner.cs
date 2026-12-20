using System;
using System.Collections.Generic;

namespace UltimoRefugio.Decor
{
    /// <summary>Parches bajos de hierba y maleza sobre la calzada de calles normales (nunca autopistas ni pistas); sin colisión.</summary>
    internal sealed class RoadGrowthPlanner
    {
        /// <summary>Nulo si la red de carreteras aún no está lista (la celda espera).</summary>
        public List<DecorSpot> Plan(int cx, int cy, Random r, Budget budget, RoadClearance road)
        {
            var spots = new List<DecorSpot>();
            if (budget.Growth <= 0) return spots;
            if (!road.Ready) return null;
            for (int patch = 0; patch < budget.Growth * 4 && spots.Count < budget.Growth; patch++)
            {
                PlanHelp.InCell(cx, cy, r, out float x, out float y);
                int pieces = r.Next(3, 7);
                for (int i = 0; i < pieces && spots.Count < budget.Growth; i++)
                {
                    PlanHelp.Around(r, x, y, 1.5f, out float sx, out float sy);
                    if (!road.Measure(sx, sy, out float d, out float z, out bool highway, out bool track)) return null;
                    if (float.IsNaN(z) || highway || track || d > RoadClearance.Half(false)) continue;
                    int v = r.Next(100);
                    var kind = v < 60 ? DecorKind.Grass : v < 90 ? DecorKind.Weed : DecorKind.Bush;
                    var spot = PlanHelp.Spot(kind, sx, sy, z, r, false);
                    spot.AllowRoad = true;
                    spot.LowOnly = true;
                    spots.Add(spot);
                }
            }
            return spots;
        }
    }
}
