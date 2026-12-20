using System;
using System.Collections.Generic;

namespace UltimoRefugio.Decor
{
    /// <summary>Montones de escombros, basura suelta y vallas caídas junto a la calzada, nunca sobre ella.</summary>
    internal sealed class RubblePlanner
    {
        /// <summary>Nulo si la red de carreteras aún no está lista (la celda espera).</summary>
        public List<DecorSpot> Plan(int cx, int cy, Random r, Budget budget, RoadClearance road)
        {
            var spots = new List<DecorSpot>();
            if (budget.Piles + budget.Loose + budget.Fences == 0) return spots;
            if (!road.Ready) return null;
            for (int i = 0; i < budget.Piles; i++)
                if (r.Next(100) < budget.PileChance && PlanHelp.Strip(cx, cy, r, road, 1.5f, 5f, 10, out float x, out float y, out _, out _))
                    if (!Pile(spots, x, y, r, road, budget.Wrecks && r.Next(100) < 60)) return null;
            for (int i = 0; i < budget.Loose; i++)
                if (PlanHelp.Strip(cx, cy, r, road, 1f, 3f, 6, out float x, out float y, out float z, out _))
                {
                    int v = r.Next(100);
                    spots.Add(PlanHelp.Spot(v < 45 ? DecorKind.Bag : v < 70 ? DecorKind.Bin : DecorKind.Litter, x, y, z, r, true));
                }
            for (int i = 0; i < budget.Fences; i++)
                if (PlanHelp.Strip(cx, cy, r, road, 1f, 4f, 6, out float x, out float y, out float z, out _))
                {
                    var fence = PlanHelp.Spot(DecorKind.Fence, x, y, z, r, true);
                    fence.Roll = 88f + (float)r.NextDouble() * 4f;
                    spots.Add(fence);
                }
            return spots;
        }

        private static bool Pile(List<DecorSpot> spots, float x, float y, Random r, RoadClearance road, bool wreck)
        {
            int pieces = r.Next(4, 9);
            for (int k = 0; k < pieces; k++)
            {
                PlanHelp.Around(r, x, y, 2.5f, out float sx, out float sy);
                if (!road.Measure(sx, sy, out float d, out float z, out bool highway)) return false;
                float half = RoadClearance.Half(highway);
                if (d < half + 1f) continue;
                int v = r.Next(100);
                var kind = v < 50 ? DecorKind.Pile : v < 75 ? DecorKind.Block : DecorKind.Litter;
                if (wreck && k == 0 && d >= half + 3f) kind = DecorKind.Wreck;
                var spot = PlanHelp.Spot(kind, sx, sy, z, r, true);
                spot.Pitch = (float)(r.NextDouble() * 16 - 8);
                spot.Roll = (float)(r.NextDouble() * 16 - 8);
                spots.Add(spot);
            }
            return true;
        }
    }
}
