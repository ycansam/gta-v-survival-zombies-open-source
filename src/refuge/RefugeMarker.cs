using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Refuges
{
    /// <summary>Dibujo de los marcadores de punto de refugio al estilo de una misión de GTA (cilindro, flecha, anillo, luz y rayo).</summary>
    internal static class RefugeMarker
    {
        // Ajustables.
        public const float BeamHeight = 150f, BeamWidth = 0.3f, CylinderHeight = 1.6f, ArrowHeight = 2.4f, SmallConeHeight = 1.4f, LightRange = 7f;
        public static readonly Color Available = Color.FromArgb(240, 190, 60);
        public static readonly Color Inside = Color.FromArgb(80, 220, 100);
        public static readonly Color Blocked = Color.FromArgb(230, 60, 50);
        public static readonly Color Assigned = Color.FromArgb(80, 160, 240);

        /// <summary>Marcador completo del punto destacado: cilindro que se llena con el progreso, anillos, flecha, luz y rayo.</summary>
        public static void Full(Vector3 g, Color tone, float progress, bool near)
        {
            int t = Game.GameTime;
            float d = RefugePoints.ExactRadius * 2f;
            Shape(1, g, d, d, CylinderHeight, tone, (int)(55 + 110 * progress), false, false);
            if (progress > 0f) Shape(1, g, d * 0.9f, d * 0.9f, 0.3f + 2.7f * progress, tone, 110, false, false);
            Shape(25, g + new Vector3(0f, 0f, 0.05f), d, d, d, tone, 200, false, false);
            float f = (t % 1600) / 1600f;
            Shape(25, g + new Vector3(0f, 0f, 0.05f), d * (1f + 0.5f * f), d * (1f + 0.5f * f), d, tone, (int)(160 * (1f - f)), false, false);
            float bob = 0.25f * (float)System.Math.Sin(t / 350.0);
            Shape(2, g + new Vector3(0f, 0f, ArrowHeight + bob), 0.7f, 0.7f, 0.9f, tone, 230, false, true);
            Shape(1, g, BeamWidth, BeamWidth, BeamHeight * 2f, tone, 60, false, false);
            if (near) Light(g + new Vector3(0f, 0f, 1f), tone, LightRange, 3f);
        }

        /// <summary>Solo el rayo de luz (punto destacado lejano, con el suelo aún sin cargar).</summary>
        public static void Beam(Vector3 g) => Shape(1, g, BeamWidth, BeamWidth, BeamHeight * 2f, Available, 60, false, false);

        /// <summary>Cono pequeño de los puntos que no son el destacado.</summary>
        public static void Small(Vector3 g, Color tone) =>
            Shape(2, g + new Vector3(0f, 0f, SmallConeHeight), 0.4f, 0.4f, 0.5f, tone, 170, false, true);

        /// <summary>Destello de «refugio establecido»: anillo que se expande y luz que se apaga (f de 0 a 1).</summary>
        public static void Flash(Vector3 g, float f)
        {
            float d = RefugePoints.ExactRadius * 2f * (1f + 3f * f);
            int a = (int)(220 * (1f - f));
            Shape(25, g + new Vector3(0f, 0f, 0.05f), d, d, d, Assigned, a, false, false);
            Shape(1, g, BeamWidth * 2f, BeamWidth * 2f, BeamHeight * 2f, Assigned, a / 2, false, false);
            Light(g + new Vector3(0f, 0f, 1f), Assigned, 12f, 8f * (1f - f));
        }

        private static void Light(Vector3 p, Color c, float range, float intensity) =>
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, p.X, p.Y, p.Z, (int)c.R, (int)c.G, (int)c.B, range, intensity);

        private static void Shape(int type, Vector3 p, float sx, float sy, float sz, Color c, int alpha, bool bob, bool rotate) =>
            Function.Call(Hash.DRAW_MARKER, type, p.X, p.Y, p.Z, 0f, 0f, 0f, 0f, 0f, 0f, sx, sy, sz,
                (int)c.R, (int)c.G, (int)c.B, System.Math.Max(0, System.Math.Min(255, alpha)), bob, false, 2, rotate, 0, 0, false);
    }
}
