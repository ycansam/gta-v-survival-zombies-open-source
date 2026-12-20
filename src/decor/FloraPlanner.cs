using System;
using System.Collections.Generic;
using UltimoRefugio.Config;

namespace UltimoRefugio.Decor
{
    /// <summary>Manchas de hierba, arbustos y árboles: abundantes en parques y a ratos junto a las calles.</summary>
    internal sealed class FloraPlanner
    {
        /// <summary>Nulo si la red de carreteras aún no está lista (la celda espera).</summary>
        public List<DecorSpot> Plan(int cx, int cy, Random r, Budget budget, RoadClearance road)
        {
            var spots = new List<DecorSpot>();
            if (budget.Flora <= 0) return spots;
            if (!road.Ready) return null;
            int patches = budget.Park ? r.Next(8, 16) : r.Next(5, 11);
            for (int p = 0; p < patches && spots.Count < budget.Flora; p++)
            {
                float x, y, z = float.NaN;
                if (budget.Park)
                {
                    if (!Inside(cx, cy, r, out x, out y)) continue;
                }
                else if (!PlanHelp.Strip(cx, cy, r, road, 1.5f, 6f, 8, out x, out y, out z, out _)) continue;
                int pieces = budget.Park ? r.Next(8, 14) : r.Next(6, 11);
                float radius = budget.Park ? 6f : 3f, margin = budget.Park ? 0.5f : 1.5f;
                for (int i = 0; i < pieces && spots.Count < budget.Flora; i++)
                {
                    PlanHelp.Around(r, x, y, radius, out float sx, out float sy);
                    if (!road.Measure(sx, sy, out float d, out float roadZ, out bool highway)) return null;
                    if (d < RoadClearance.Half(highway) + margin) continue;
                    var kind = Roll(r);
                    spots.Add(PlanHelp.Spot(kind, sx, sy, roadZ, r, kind == DecorKind.Tree));
                }
            }
            return spots;
        }

        private static bool Inside(int cx, int cy, Random r, out float x, out float y)
        {
            for (int i = 0; i < 8; i++)
            {
                PlanHelp.InCell(cx, cy, r, out x, out y);
                if (ParkZones.Contains(x, y)) return true;
            }
            x = y = 0f;
            return false;
        }

        private static DecorKind Roll(Random r)
        {
            int v = r.Next(100);
            return v < 48 ? DecorKind.Grass : v < 70 ? DecorKind.Bush : v < 92 ? DecorKind.Tree : v < 97 ? DecorKind.Weed : DecorKind.Vine;
        }
    }
}
