using System;
using System.Drawing;

namespace UltimoRefugio.Ui
{
    /// <summary>
    /// Piezas del HUD con el aspecto «tarjeta»: fondo oscuro translúcido de esquinas redondeadas con sombra,
    /// medidor con icono y barra redondeada, y chip de icono más número. Todo sobre un lienzo de 1280x720.
    /// </summary>
    internal static class HudWidgets
    {
        private const float R = 10f;
        public static readonly Color CardColor = Color.FromArgb(215, 38, 41, 47);
        public static readonly Color Warn = Color.FromArgb(255, 232, 86, 72);

        public static void Card(float x, float y, float w, float h)
        {
            UiKit.Sprite("glow", x - 16f, y - 12f, w + 32f, h + 32f, Color.FromArgb(120, 0, 0, 0));
            UiKit.Rect(x + R, y, w - 2 * R, h, CardColor);
            UiKit.Rect(x, y + R, R, h - 2 * R, CardColor);
            UiKit.Rect(x + w - R, y + R, R, h - 2 * R, CardColor);
            Corner("hud_c_tl", x, y);
            Corner("hud_c_tr", x + w - R, y);
            Corner("hud_c_bl", x, y + h - R);
            Corner("hud_c_br", x + w - R, y + h - R);
        }

        private static void Corner(string name, float x, float y)
        {
            if (!UiKit.Sprite(name, x, y, R, R, CardColor)) UiKit.Rect(x, y, R, R, CardColor);
        }

        /// <summary>Icono y barra redondeada con el valor al final. Por debajo de 25 % parpadea suave en rojo.</summary>
        public static void Meter(string icon, float x, float y, float w, float fraction, Color color, string value, bool lowIsBad = true)
        {
            fraction = Math.Max(0f, Math.Min(1f, fraction));
            bool low = lowIsBad && fraction < 0.25f;
            Color tint = low ? Pulse(Warn) : color;
            Icon(icon, x, y, 18f, tint);
            float bx = x + 24f, bw = w - 24f - 36f;
            if (!UiKit.Sprite("bar_bg", bx, y + 5f, bw, 8f, Color.FromArgb(150, 0, 0, 0))) UiKit.Rect(bx, y + 5f, bw, 8f, Color.FromArgb(150, 0, 0, 0));
            float fw = Math.Max(8f, bw * fraction);
            if (fraction > 0f && !UiKit.Sprite("bar_fill", bx, y + 5f, fw, 8f, tint)) UiKit.Rect(bx, y + 5f, fw, 8f, tint);
            UiKit.Text(value, x + w, y, 0.3f, low ? Warn : UiTheme.Text, GTA.UI.Alignment.Right);
        }

        /// <summary>Icono pequeño con un número a su derecha.</summary>
        public static void Chip(string icon, float x, float y, string value, Color tint, bool pulse = false)
        {
            Icon(icon, x, y + 1f, 16f, pulse ? Pulse(tint) : tint);
            UiKit.Text(value, x + 21f, y + 1f, 0.3f, UiTheme.Text);
        }

        public static void Icon(string name, float x, float y, float size, Color tint)
        {
            if (!UiKit.Sprite(name, x, y, size, size, tint)) UiKit.Rect(x + 3f, y + 3f, size - 6f, size - 6f, tint);
        }

        /// <summary>Color que respira entre su tono y uno más tenue (aviso discreto).</summary>
        public static Color Pulse(Color c)
        {
            double k = 0.65 + 0.35 * Math.Sin(GTA.Game.GameTime / 220.0);
            return Color.FromArgb(c.A, (int)(c.R * k), (int)(c.G * k), (int)(c.B * k));
        }

        public static Color Lerp(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
    }
}
