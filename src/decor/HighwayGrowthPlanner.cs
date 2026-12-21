using System;
using System.Collections.Generic;

namespace UltimoRefugio.Decor
{
    /// <summary>Hierba y maleza baja, sin colisión, en arcenes y borde de autopistas y pistas (3 a 9 m del eje).</summary>
    internal sealed class HighwayGrowthPlanner
    {
        /// <summary>Nulo si la red de carreteras aún no está lista (la celda espera).</summary>
        public List<DecorSpot> Plan(int cx, int cy, Random r, Budget budget, RoadClearance road)
        {
            var spots = new List<DecorSpot>();
            if (budget.HighGrowth <= 0) return spots;
            if (!road.Ready) return null;
            for (int patch = 0; patch < budget.HighGrowth && spots.Count < budget.HighGrowth; patch++)
            {
                float x = 0f, y = 0f;
                bool found = false;
                for (int t = 0; t < 8 && !found; t++)
                {
                    PlanHelp.InCell(cx, cy, r, out x, out y);
                    found = road.Measure(x, y, out float d, out _, out bool highway, out bool track) && (highway || track) && d >= 3f && d <= 9f;
                }
                if (!found) continue;
                int pieces = r.Next(2, 4);
                for (int i = 0; i < pieces && spots.Count < budget.HighGrowth; i++)
                {
                    PlanHelp.Around(r, x, y, 1.5f, out float sx, out float sy);
                    if (!road.Measure(sx, sy, out float d, out float z, out bool highway, out bool track)) return null;
                    if (float.IsNaN(z) || !(highway || track) || d < 3f || d > 9f) continue;
                    var kind = BiomeMix.Shoulder(Biomes.At(sx, sy), r);
                    var spot = PlanHelp.Spot(kind, sx, sy, z, r, false);
                    spot.AllowRoad = true;
                    // En el arcén la hierba crece alta; solo las matas se acotan de tamaño.
                    if (kind == DecorKind.Bush) spot.MaxSide = 2.5f;
                    spots.Add(spot);
                }
            }
            return spots;
        }
    }
}
