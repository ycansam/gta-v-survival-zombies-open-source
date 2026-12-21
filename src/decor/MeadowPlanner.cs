using System;
using System.Collections.Generic;
using UltimoRefugio.Config;

namespace UltimoRefugio.Decor
{
    /// <summary>
    /// Praderas extensas de hierba baja sin colisión: un ruido suave por coordenadas (rejilla de 60 m y de 25 m) decide dónde hay pradera,
    /// así que cruzan celdas sin cortes. Cubren calzada de calles normales, aceras, solares y parques; en autopistas y pistas, nada.
    /// </summary>
    internal sealed class MeadowPlanner
    {
        private const float Grid = 60f, Fine = 25f, Step = 2.4f, Jitter = 0.7f, Fade = 0.15f;

        /// <summary>Nulo si la red de carreteras aún no está lista (la celda espera).</summary>
        public List<DecorSpot> Plan(int cx, int cy, Random r, int seed, Budget budget, RoadClearance road, int cap)
        {
            var spots = new List<DecorSpot>();
            if (!budget.Meadow) return spots;
            if (!road.Ready) return null;
            float size = DecorSettings.Cell;
            for (float gx = 0f; gx < size; gx += Step)
                for (float gy = 0f; gy < size; gy += Step)
                {
                    float x = cx * size + gx + (float)(r.NextDouble() * 2 - 1) * Jitter, y = cy * size + gy + (float)(r.NextDouble() * 2 - 1) * Jitter;
                    float n = Noise(x, y, seed);
                    var biome = Biomes.At(x, y);
                    float threshold = Biomes.MeadowThreshold(biome, budget.Park);
                    if (n <= threshold || r.NextDouble() > Smooth((n - threshold) / Fade)) continue;
                    if (!road.Measure(x, y, out float d, out float z, out bool highway, out bool track)) return null;
                    if ((highway || track) && d < 16f) continue;
                    var kind = BiomeMix.Meadow(biome, r);
                    var spot = PlanHelp.Spot(kind, x, y, z, r, false);
                    spot.AllowRoad = true;
                    spot.LowOnly = kind == DecorKind.Bush;
                    spot.Meadow = true;
                    spot.Sparse = r.Next(2) == 0;
                    spots.Add(spot);
                }
            Trim(spots, r, cap);
            return spots;
        }

        // Quita al azar el exceso sobre el tope de la celda, para que no se corte por un lado.
        private static void Trim(List<DecorSpot> spots, Random r, int cap)
        {
            while (spots.Count > cap)
            {
                int i = r.Next(spots.Count);
                spots[i] = spots[spots.Count - 1];
                spots.RemoveAt(spots.Count - 1);
            }
        }

        private static float Smooth(float t) => t >= 1f ? 1f : t <= 0f ? 0f : t * t * (3f - 2f * t);

        private static float Noise(float x, float y, int seed) => 0.7f * Value(x / Grid, y / Grid, seed) + 0.3f * Value(x / Fine + 17.3f, y / Fine + 9.1f, seed ^ 0x5bd1);

        private static float Value(float x, float y, int seed)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float fx = Smooth(x - ix), fy = Smooth(y - iy);
            float a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed), c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
            float top = a + (b - a) * fx, bottom = c + (d - c) * fx;
            return top + (bottom - top) * fy;
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }
}
