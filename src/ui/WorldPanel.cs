using System;
using System.Drawing;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Ui
{
    /// <summary>Ayudas para paneles pegados a un punto del mundo: proyección a pantalla, desvanecimiento y escala según la distancia.</summary>
    internal static class WorldPanel
    {
        private const float FullUntil = 2.5f, GoneAt = 7f;

        /// <summary>Punto del mundo en el lienzo de 1280x720; falso si queda fuera de la pantalla.</summary>
        public static bool Project(Vector3 at, out float sx, out float sy)
        {
            var x = new OutputArgument();
            var y = new OutputArgument();
            sx = sy = 0f;
            if (!Function.Call<bool>(Hash.GET_SCREEN_COORD_FROM_WORLD_COORD, at.X, at.Y, at.Z, x, y)) return false;
            sx = x.GetResult<float>() * 1280f;
            sy = y.GetResult<float>() * 720f;
            return true;
        }

        /// <summary>Opacidad de 0 a 1: entera hasta 2,5 m y bajando en línea recta hasta 7 m. Bajo 0,05 no se dibuja.</summary>
        public static float Fade(float distance) =>
            distance <= FullUntil ? 1f : Math.Max(0f, 1f - (distance - FullUntil) / (GoneAt - FullUntil));

        public static bool Visible(float fade) => fade >= 0.05f;

        /// <summary>Tamaño relativo: 1 de cerca y hasta 0,85 de lejos.</summary>
        public static float Scale(float distance) => Math.Max(0.85f, Math.Min(1f, FullUntil / Math.Max(distance, 0.01f)));

        /// <summary>Acota un valor al rango; si el rango es inválido (panel mayor que la pantalla) manda el mínimo.</summary>
        public static float Clamp(float v, float min, float max) => Math.Max(min, Math.Min(max, v));

        public static Color Tint(Color color, float fade) => Color.FromArgb((int)(color.A * fade), color);
    }
}
