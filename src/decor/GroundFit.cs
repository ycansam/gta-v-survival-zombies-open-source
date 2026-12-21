using GTA;
using GTA.Math;

namespace UltimoRefugio.Decor
{
    /// <summary>
    /// Apoya la vegetación baja en el suelo sin que flote. Mide el terreno bajo la huella real de la pieza (rejilla 3x3 sobre
    /// su caja, girada por su rumbo y con el desplazamiento de su modelo) y la baja hasta el punto más bajo; en pendiente
    /// la entierra un poco más, de modo que el terreno alto la tapa en lugar de dejarla colgando.
    /// </summary>
    internal static class GroundFit
    {
        private const float BaseSink = 0.08f, SlopeSink = 0.3f, MaxSink = 0.35f, MaxJump = 3f, MaxHalfSpan = 2.5f;

        /// <summary>El origen de la vegetación está en su base: solo se compensa una malla que empiece por encima del origen.</summary>
        public static float Base(Vector3 lo) => System.Math.Max(lo.Z, 0f);

        public static bool Soft(DecorKind kind) => kind == DecorKind.Grass || kind == DecorKind.Weed || kind == DecorKind.Bush;

        /// <summary>
        /// Altura a la que poner el ORIGEN de la pieza. <paramref name="x"/>, <paramref name="y"/> es ese origen,
        /// <paramref name="refZ"/> una altura de suelo aproximada, <paramref name="heading"/> el rumbo en grados y
        /// <paramref name="lo"/>/<paramref name="hi"/> las esquinas locales del modelo.
        /// </summary>
        public static float Z(float x, float y, float refZ, float heading, Vector3 lo, Vector3 hi)
        {
            float rad = heading * (float)System.Math.PI / 180f, cos = (float)System.Math.Cos(rad), sin = (float)System.Math.Sin(rad);
            float x0 = System.Math.Max(lo.X, -MaxHalfSpan), x1 = System.Math.Min(hi.X, MaxHalfSpan);
            float y0 = System.Math.Max(lo.Y, -MaxHalfSpan), y1 = System.Math.Min(hi.Y, MaxHalfSpan);
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    float lx = x0 + (x1 - x0) * i / 2f, ly = y0 + (y1 - y0) * j / 2f;
                    float wx = x + lx * cos - ly * sin, wy = y + lx * sin + ly * cos;
                    float h = World.GetGroundHeight(new Vector3(wx, wy, refZ + 3f));
                    if (h == 0f || System.Math.Abs(h - refZ) > MaxJump) continue;
                    if (h < low) low = h;
                    if (h > high) high = h;
                }
            if (low == float.MaxValue) return refZ - Base(lo) - BaseSink;
            float sink = BaseSink + System.Math.Min(SlopeSink * (high - low), MaxSink - BaseSink);
            return low - Base(lo) - sink;
        }
    }
}
