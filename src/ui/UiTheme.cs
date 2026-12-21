using System.Drawing;

namespace UltimoRefugio.Ui
{
    /// <summary>Paleta común de la interfaz: gris carbón con un acento ámbar, texto claro y secundario atenuado.</summary>
    internal static class UiTheme
    {
        public static readonly Color Shadow = Color.FromArgb(70, 0, 0, 0);
        public static readonly Color Panel = Color.FromArgb(245, 16, 19, 25);
        public static readonly Color Panel2 = Color.FromArgb(255, 24, 28, 36);
        public static readonly Color Line = Color.FromArgb(255, 44, 52, 64);
        public static readonly Color Accent = Color.FromArgb(255, 217, 164, 65);
        public static readonly Color Text = Color.FromArgb(255, 232, 236, 242);
        public static readonly Color Muted = Color.FromArgb(255, 141, 151, 168);
        public static readonly Color Slot = Color.FromArgb(255, 33, 38, 48);
        public static readonly Color SlotEmpty = Color.FromArgb(190, 27, 31, 39);
        public static readonly Color Lifted = Color.FromArgb(255, 96, 168, 232);
        public static readonly Color Good = Color.FromArgb(255, 110, 190, 120);
        public static readonly Color Bad = Color.FromArgb(255, 226, 90, 80);
    }
}
