using System.Drawing;

namespace UltimoRefugio.Ui
{
    /// <summary>Paleta común de la interfaz: gris grafito con un acento ámbar, texto claro y secundario atenuado.</summary>
    internal static class UiTheme
    {
        public static readonly Color Shadow = Color.FromArgb(70, 0, 0, 0);
        public static readonly Color Panel = Color.FromArgb(250, 38, 41, 47);
        public static readonly Color Panel2 = Color.FromArgb(255, 52, 56, 64);
        public static readonly Color Line = Color.FromArgb(255, 92, 99, 111);
        public static readonly Color Accent = Color.FromArgb(255, 236, 178, 70);
        public static readonly Color Text = Color.FromArgb(255, 246, 247, 250);
        public static readonly Color Muted = Color.FromArgb(255, 189, 196, 208);
        public static readonly Color Slot = Color.FromArgb(255, 70, 75, 86);
        public static readonly Color SlotEmpty = Color.FromArgb(235, 45, 49, 56);
        public static readonly Color Lifted = Color.FromArgb(255, 112, 184, 246);
        public static readonly Color Good = Color.FromArgb(255, 126, 208, 136);
        public static readonly Color Bad = Color.FromArgb(255, 244, 112, 100);
        public static readonly Color Ink = Color.FromArgb(255, 28, 30, 35);
    }
}
