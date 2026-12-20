using System;
using UltimoRefugio.Config;

namespace UltimoRefugio.Decor
{
    /// <summary>Utilidades comunes de los planificadores: puntos al azar y distancia a la calzada.</summary>
    internal static class PlanHelp
    {
        public static void InCell(int cx, int cy, Random r, out float x, out float y)
        {
            x = (cx + (float)r.NextDouble()) * DecorSettings.Cell;
            y = (cy + (float)r.NextDouble()) * DecorSettings.Cell;
        }

        public static void Around(Random r, float x, float y, float radius, out float ox, out float oy)
        {
            double angle = r.NextDouble() * Math.PI * 2, distance = Math.Sqrt(r.NextDouble()) * radius;
            ox = x + (float)(Math.Cos(angle) * distance);
            oy = y + (float)(Math.Sin(angle) * distance);
        }

        /// <summary>Un punto de la celda cuya distancia a la calzada esté entre half+from y half+to.</summary>
        public static bool Strip(int cx, int cy, Random r, RoadClearance road, float from, float to, int tries,
            out float x, out float y, out float roadZ, out float half)
        {
            for (int i = 0; i < tries; i++)
            {
                InCell(cx, cy, r, out x, out y);
                if (!road.Measure(x, y, out float d, out roadZ, out bool highway)) continue;
                half = RoadClearance.Half(highway);
                if (d >= half + from && d <= half + to) return true;
            }
            x = y = roadZ = half = 0f;
            return false;
        }

        public static DecorSpot Spot(DecorKind kind, float x, float y, float roadZ, Random r, bool collide) => new DecorSpot
        {
            Kind = kind, X = x, Y = y, RoadZ = roadZ, Heading = r.Next(360), Pick = r.Next(10000), Collide = collide,
        };
    }
}
