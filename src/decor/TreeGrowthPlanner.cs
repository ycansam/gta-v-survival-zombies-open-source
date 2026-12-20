using System;
using System.Collections.Generic;

namespace UltimoRefugio.Decor
{
    /// <summary>Arboledas de 2-4 árboles grandes con arbustos altos entre medias, en las franjas laterales de las calles.</summary>
    internal sealed class TreeGrowthPlanner
    {
        private const float MinTreeHeight = 5f, MinBushHeight = 1.7f, FromHalf = 2f, ToHalf = 9f, Apart = 4f;

        /// <summary>Nulo si la red de carreteras aún no está lista (la celda espera).</summary>
        public List<DecorSpot> Plan(int cx, int cy, Random r, Budget budget, RoadClearance road)
        {
            var spots = new List<DecorSpot>();
            if (budget.Trees <= 0) return spots;
            if (!road.Ready) return null;
            int wanted = budget.Trees + r.Next(0, 3), trees = 0;
            for (int g = 0; g < wanted && trees < wanted; g++)
            {
                if (!Anchor(cx, cy, r, road, out float ax, out float ay)) continue;
                int size = r.Next(2, 5);
                for (int i = 0; i < size && trees < wanted; i++)
                {
                    PlanHelp.Around(r, ax, ay, 5f, out float x, out float y);
                    if (!Strip(x, y, road, out float z) || Crowded(spots, x, y)) continue;
                    var tree = PlanHelp.Spot(DecorKind.Tree, x, y, z, r, true);
                    tree.MinHeight = MinTreeHeight;
                    spots.Add(tree);
                    trees++;
                    Shrub(spots, r, ax, ay, road);
                }
            }
            return spots;
        }

        // Prefiere esquinas (dos tramos cerca); si no hay, el primer punto válido.
        private static bool Anchor(int cx, int cy, Random r, RoadClearance road, out float x, out float y)
        {
            var frames = new List<SegFrame>();
            bool found = false;
            float fx = 0f, fy = 0f;
            for (int t = 0; t < 10; t++)
            {
                PlanHelp.InCell(cx, cy, r, out x, out y);
                if (!Strip(x, y, road, out _)) continue;
                if (!found) { found = true; fx = x; fy = y; }
                road.Frames(x, y, 22f, frames);
                var keys = new HashSet<(int, int)>();
                foreach (var f in frames) keys.Add((f.Lo, f.Hi));
                if (keys.Count >= 2) return true;
            }
            x = fx;
            y = fy;
            return found;
        }

        private static bool Strip(float x, float y, RoadClearance road, out float z)
        {
            if (!road.Measure(x, y, out float d, out z, out bool highway, out bool track) || highway || track) return false;
            float half = RoadClearance.Half(false);
            return d >= half + FromHalf && d <= half + ToHalf;
        }

        private static bool Crowded(List<DecorSpot> spots, float x, float y)
        {
            foreach (var s in spots)
                if (s.Kind == DecorKind.Tree && (s.X - x) * (s.X - x) + (s.Y - y) * (s.Y - y) < Apart * Apart) return true;
            return false;
        }

        private static void Shrub(List<DecorSpot> spots, Random r, float ax, float ay, RoadClearance road)
        {
            for (int i = r.Next(0, 3); i > 0; i--)
            {
                PlanHelp.Around(r, ax, ay, 6f, out float x, out float y);
                if (!Strip(x, y, road, out float z)) continue;
                var bush = PlanHelp.Spot(DecorKind.Bush, x, y, z, r, false);
                bush.MinHeight = MinBushHeight;
                spots.Add(bush);
            }
        }
    }
}
