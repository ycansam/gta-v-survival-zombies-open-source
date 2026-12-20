using System;
using System.Collections.Generic;

namespace UltimoRefugio.Decor
{
    /// <summary>Carcasas alineadas como coches abandonados al borde de la calzada (nunca en autopistas ni pistas).</summary>
    internal static class WreckRow
    {
        private const float Near = 1f, Far = 4f;

        public static void Plan(List<DecorSpot> spots, Random r, float x0, float y0, float size, RoadClearance road, GapGuard guard, bool bus)
        {
            float half = RoadClearance.Half(false);
            var frames = new List<SegFrame>();
            for (int t = 0; t < 20; t++)
            {
                float ax = x0 + (float)r.NextDouble() * size, ay = y0 + (float)r.NextDouble() * size;
                if (!road.Measure(ax, ay, out float d, out _, out bool highway, out bool track) || highway || track) continue;
                if (d < half + Near || d > half + Far) continue;
                road.Frames(ax, ay, d + 1f, frames);
                if (frames.Count == 0) continue;
                var f = frames[0];
                foreach (var q in frames) if (q.Dist < f.Dist) f = q;
                Row(spots, r, ax, ay, f.Dx, f.Dy, road, guard, bus, half);
                return;
            }
        }

        private static void Row(List<DecorSpot> spots, Random r, float ax, float ay, float dx, float dy, RoadClearance road, GapGuard guard, bool bus, float half)
        {
            int count = r.Next(2, 6);
            float baseHeading = (float)(Math.Atan2(-dx, dy) * 180.0 / Math.PI), offset = 0f;
            for (int k = 0; k < count; k++)
            {
                bool isBus = bus && k == 0;
                float x = ax + dx * offset, y = ay + dy * offset;
                offset += 5f + (float)r.NextDouble() * 2f + (isBus ? 2.5f : 0f);
                if (!road.Measure(x, y, out float d, out float z, out bool highway, out bool track) || highway || track) break;
                if (d < half + Near || d > half + Far) break;
                if (d <= 7f && !guard.TryAdd(x, y, isBus ? 2.5f : 1.8f, out z)) break;
                var wreck = PlanHelp.Spot(DecorKind.Wreck, x, y, z, r, true);
                wreck.AllowRoad = true;
                wreck.Prefix = isBus ? "prop_rub_buswreck" : "prop_rub_carwreck_";
                wreck.Heading = baseHeading + (r.Next(2) == 0 ? 0f : 180f) + (float)(r.NextDouble() * 30 - 15);
                if (r.Next(100) < 10) wreck.Roll = 90f + (float)r.NextDouble() * 90f;
                spots.Add(wreck);
                Around(spots, r, x, y, road, half);
            }
        }

        // Neumáticos y escombros en torno a la carcasa, siempre fuera de la calzada.
        private static void Around(List<DecorSpot> spots, Random r, float x, float y, RoadClearance road, float half)
        {
            int extra = r.Next(0, 3);
            for (int i = 0; i < extra; i++)
            {
                PlanHelp.Around(r, x, y, 3f, out float sx, out float sy);
                if (!road.Measure(sx, sy, out float d, out float z, out bool highway, out bool track) || highway || track || d < half + Near || d > half + Far + 0.5f) continue;
                var piece = PlanHelp.Spot(r.Next(100) < 70 ? DecorKind.Pile : DecorKind.Block, sx, sy, z, r, true);
                piece.MaxSide = 3f;
                spots.Add(piece);
            }
        }
    }
}
