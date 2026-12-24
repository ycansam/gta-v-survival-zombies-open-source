using System;

namespace UltimoRefugio.Infected
{
    /// <summary>El juego solo dice si hay una explosión dentro de una caja: se sitúa partiéndola por mitades.</summary>
    internal static class BlastFinder
    {
        private const int Steps = 8;

        /// <param name="inBox">Pregunta por la caja (mínimos x, y, z; máximos x, y, z).</param>
        public static bool Locate(Func<float, float, float, float, float, float, bool> inBox,
            float x, float y, float z, float half, out float bx, out float by, out float bz)
        {
            float x0 = x - half, y0 = y - half, z0 = z - half, x1 = x + half, y1 = y + half, z1 = z + half;
            bx = by = bz = 0f;
            if (!inBox(x0, y0, z0, x1, y1, z1)) return false;
            for (int i = 0; i < Steps; i++)
            {
                float mid = (x0 + x1) / 2f;
                if (inBox(x0, y0, z0, mid, y1, z1)) x1 = mid; else x0 = mid;
                mid = (y0 + y1) / 2f;
                if (inBox(x0, y0, z0, x1, mid, z1)) y1 = mid; else y0 = mid;
                mid = (z0 + z1) / 2f;
                if (inBox(x0, y0, z0, x1, y1, mid)) z1 = mid; else z0 = mid;
            }
            bx = (x0 + x1) / 2f;
            by = (y0 + y1) / 2f;
            bz = (z0 + z1) / 2f;
            return true;
        }
    }
}
