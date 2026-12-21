using System.Drawing;
using GTA.UI;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Menus
{
    /// <summary>Dibujo del menú de partida con el kit de interfaz; no decide nada.</summary>
    internal static class GameMenuView
    {
        private const float Width = 640f, RowH = 46f;

        public static void DrawMain(int selected)
        {
            int n = MenuRows.All.Length;
            float h = 48f + 12f + n * RowH + 50f, x = (1280f - Width) / 2f, y = (720f - h) / 2f;
            UiKit.Panel(x, y, Width, h, "Último Refugio", "Menú");
            float ry = y + 60f;
            for (int i = 0; i < n; i++, ry += RowH)
            {
                var row = MenuRows.All[i];
                bool on = i == selected;
                if (on)
                {
                    UiKit.Rect(x + 10f, ry, Width - 20f, RowH - 4f, Color.FromArgb(40, UiTheme.Accent));
                    UiKit.Rect(x + 10f, ry, 3f, RowH - 4f, UiTheme.Accent);
                }
                UiKit.Sprite(row.Icon, x + 26f, ry + 8f, 26f, 26f, on ? UiTheme.Accent : UiTheme.Muted);
                UiKit.Text(row.Label, x + 66f, ry + 8f, 0.4f, on ? UiTheme.Text : UiTheme.Muted);
                UiKit.Text(row.Description, x + Width - 26f, ry + 12f, 0.3f, UiTheme.Muted, Alignment.Right);
            }
            Hints(x + 20f, y + h - 36f, "Elegir", "Cerrar");
        }

        public static void DrawConfirm(MenuRow row, float progress)
        {
            const float w = 560f, h = 230f;
            float x = (1280f - w) / 2f, y = (720f - h) / 2f;
            UiKit.Panel(x, y, w, h, row.Label, "Confirmar");
            UiKit.Text(row.ConfirmText, x + 24f, y + 70f, 0.38f, UiTheme.Text);
            UiKit.Text("Mantén " + InputGlyphs.Accept + " para confirmar", x + 24f, y + 108f, 0.36f, UiTheme.Muted);
            UiKit.Bar(x + 24f, y + 140f, w - 48f, 14f, progress, UiTheme.Bad);
            float kx = x + 24f;
            kx += UiKit.Hint(InputGlyphs.Accept, "Mantener: confirmar", kx, y + h - 40f);
            UiKit.Hint(InputGlyphs.Cancel, "Cancelar", kx, y + h - 40f);
        }

        public static void DrawHelp(string[] lines)
        {
            float h = 48f + 20f + lines.Length * 24f + 56f, x = (1280f - Width) / 2f, y = (720f - h) / 2f;
            UiKit.Panel(x, y, Width, h, "Ayuda de controles", InputGlyphs.Pad ? "Mando" : "Teclado");
            float ly = y + 64f;
            for (int i = 0; i < lines.Length; i++, ly += 24f)
                UiKit.Text(lines[i], x + 24f, ly, 0.32f, i == 0 ? UiTheme.Accent : UiTheme.Text);
            UiKit.Hint(InputGlyphs.Cancel, "Volver", x + 20f, y + h - 36f);
        }

        private static void Hints(float x, float y, string accept, string cancel)
        {
            x += UiKit.Hint(InputGlyphs.Navigate, "Moverse", x, y, InputGlyphs.Pad ? "dpad" : null);
            x += UiKit.Hint(InputGlyphs.Accept, accept, x, y);
            UiKit.Hint(InputGlyphs.Cancel, cancel, x, y);
        }
    }
}
