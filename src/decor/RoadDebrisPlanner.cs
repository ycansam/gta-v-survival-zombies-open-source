using System;
using System.Collections.Generic;
using UltimoRefugio.Config;

namespace UltimoRefugio.Decor
{
    /// <summary>
    /// Destrozo sobre la calzada de calles normales, por tramos de 50 m: ligero (55 %), medio (30 %) o denso (15 %).
    /// Los montones se agrupan; GapGuard asegura siempre un hueco de 3,5 m por sección.
    /// </summary>
    internal sealed class RoadDebrisPlanner
    {
        private const float Block = 50f, Margin = 4f;

        /// <summary>Nulo si la red de carreteras aún no está lista (la celda espera).</summary>
        public List<DecorSpot> Plan(int cx, int cy, int seed, Budget budget, RoadClearance road)
        {
            var spots = new List<DecorSpot>();
            if (!budget.Debris) return spots;
            if (!road.Ready) return null;
            int per = (int)(DecorSettings.Cell / Block);
            for (int i = 0; i < per; i++)
                for (int j = 0; j < per; j++)
                {
                    int bx = cx * per + i, by = cy * per + j;
                    PlanBlock(spots, bx, by, new Random(seed ^ bx * 73856093 ^ by * 19349663), road, budget);
                }
            return spots;
        }

        private static void PlanBlock(List<DecorSpot> spots, int bx, int by, Random r, RoadClearance road, Budget budget)
        {
            int roll = r.Next(100), level = roll < 55 ? 0 : roll < 85 ? 1 : 2;
            var guard = new GapGuard(road);
            float x0 = bx * Block + Margin, y0 = by * Block + Margin, size = Block - Margin * 2f;
            if (!Anchor(r, x0, y0, size, road, out float ax, out float ay)) return;
            if (level == 0) DebrisStats.Light++;
            else if (level == 1) DebrisStats.Medium++;
            else DebrisStats.Dense++;
            int clusters = level == 2 ? r.Next(2, 4) : 1;
            for (int c = 0; c < clusters; c++)
            {
                if (c > 0)
                {
                    PlanHelp.Around(r, ax, ay, 14f, out float nx, out float ny);
                    if (nx < x0 || ny < y0 || nx > x0 + size || ny > y0 + size) continue;
                    ax = nx;
                    ay = ny;
                }
                int pieces = level == 0 ? r.Next(2, 5) : level == 1 ? r.Next(6, 13) : r.Next(6, 11);
                float spread = level == 0 ? 10f : level == 1 ? 3.5f : 5f;
                for (int k = 0; k < pieces; k++) AddPiece(spots, r, level, ax, ay, spread, x0, y0, size, guard);
            }
            if (level >= 1 && r.Next(100) < (level == 2 ? 65 : 30))
                WreckRow.Plan(spots, r, x0, y0, size, road, guard, budget.Avenue && r.Next(100) < 12);
        }

        private static bool Anchor(Random r, float x0, float y0, float size, RoadClearance road, out float x, out float y)
        {
            for (int t = 0; t < 24; t++)
            {
                x = x0 + (float)r.NextDouble() * size;
                y = y0 + (float)r.NextDouble() * size;
                if (road.Measure(x, y, out float d, out _, out bool highway, out bool track) && !highway && !track && d <= 5f) return true;
            }
            x = y = 0f;
            return false;
        }

        private static void AddPiece(List<DecorSpot> spots, Random r, int level, float ax, float ay, float spread, float x0, float y0, float size, GapGuard guard)
        {
            PlanHelp.Around(r, ax, ay, spread, out float x, out float y);
            if (x < x0 || y < y0 || x > x0 + size || y > y0 + size) return;
            int v = r.Next(100), wreck = level == 2 ? 15 : 5;
            DecorKind kind; float side;
            if (level == 0) { kind = v < 50 ? DecorKind.Litter : v < 80 ? DecorKind.Bag : DecorKind.Pile; side = 1.2f; }
            else if (v < wreck) { kind = DecorKind.Wreck; side = 5.5f; }
            else if (v < wreck + 15) { kind = DecorKind.Block; side = 3.5f; }
            else if (v < wreck + 55) { kind = DecorKind.Pile; side = 2.5f; }
            else { kind = v < 85 ? DecorKind.Litter : DecorKind.Bag; side = 1.2f; }
            if (!guard.TryAdd(x, y, side / 2f, out float z)) return;
            var spot = PlanHelp.Spot(kind, x, y, z, r, true);
            spot.AllowRoad = true;
            spot.MaxSide = side;
            spots.Add(spot);
        }
    }
}
