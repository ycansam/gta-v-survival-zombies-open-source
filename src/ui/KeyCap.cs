using System.Drawing;
using System.Windows.Forms;
using GTA.UI;
using UltimoRefugio.Config;

namespace UltimoRefugio.Ui
{
    /// <summary>Un glifo de entrada: tecla (keycap), botón de mando (tintado) o brazo de la cruceta.</summary>
    internal struct Glyph
    {
        public string Text, Icon;
        public Color Tint;
        private Glyph(string text, string icon, Color tint) { Text = text; Icon = icon; Tint = tint; }

        public static Glyph Key(Keys key) => new Glyph(Controls.Name(key), null, UiTheme.Text);
        public static Glyph Key(string name) => new Glyph(name, null, UiTheme.Text);
        public static Glyph Dpad(string arm) => new Glyph(null, "dpad_" + arm, UiTheme.Accent);
        public static Glyph Button(string name, Color tint) => new Glyph(name, null, tint);
    }

    /// <summary>Dibuja glifos como keycaps o iconos de cruceta; mide y alinea grupos a la derecha.</summary>
    internal static class KeyCap
    {
        public const float Height = 22f, IconSize = 22f, Gap = 4f;

        public static float Width(Glyph g) => g.Icon != null ? IconSize : 16f + g.Text.Length * 7.5f;

        public static float GroupWidth(Glyph[] glyphs)
        {
            float w = 0f;
            for (int i = 0; i < glyphs.Length; i++) w += Width(glyphs[i]) + (i > 0 ? Gap : 0f);
            return w;
        }

        /// <summary>Dibuja el grupo con su borde derecho en <paramref name="right"/>.</summary>
        public static void DrawRight(Glyph[] glyphs, float right, float y)
        {
            float x = right - GroupWidth(glyphs);
            foreach (var g in glyphs) x += Draw(g, x, y) + Gap;
        }

        public static float Draw(Glyph g, float x, float y)
        {
            float w = Width(g);
            if (g.Icon != null)
            {
                if (!UiKit.Sprite(g.Icon, x, y, IconSize, IconSize, g.Tint)) DrawCross(g.Icon, x, y);
                return w;
            }
            UiKit.Rect(x, y, w, Height, UiTheme.Line);
            UiKit.Rect(x + 1f, y + 1f, w - 2f, Height - 4f, UiTheme.Slot);
            UiKit.Rect(x, y + Height - 2f, w, 2f, Color.FromArgb(160, g.Tint));
            UiKit.Text(g.Text, x + w / 2f, y + 3f, 0.3f, g.Tint, Alignment.Center, true);
            return w;
        }

        /// <summary>Sin imagen aún (calentamiento del HUD): cruz de rectángulos con el brazo activo en ámbar.</summary>
        private static void DrawCross(string icon, float x, float y)
        {
            var off = UiTheme.Line;
            var on = UiTheme.Accent;
            UiKit.Rect(x + 8f, y, 6f, 7f, icon.EndsWith("up") ? on : off);
            UiKit.Rect(x + 8f, y + 15f, 6f, 7f, icon.EndsWith("down") ? on : off);
            UiKit.Rect(x, y + 8f, 7f, 6f, icon.EndsWith("left") ? on : off);
            UiKit.Rect(x + 15f, y + 8f, 7f, 6f, icon.EndsWith("right") ? on : off);
            UiKit.Rect(x + 8f, y + 8f, 6f, 6f, off);
        }
    }
}
