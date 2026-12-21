using System.Collections.Generic;
using System.Drawing;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Menus;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Startup
{
    /// <summary>Dibujo del menú principal sobre fondo negro; no decide nada.</summary>
    internal static class MainMenuView
    {
        private const float Width = 760f, RowH = 46f, SlotH = 60f;
        public const int VisibleSlots = 7;

        public static void Backdrop()
        {
            Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
            Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 7);
            UiKit.Rect(0f, 0f, 1280f, 720f, Color.FromArgb(255, 7, 8, 10));
            UiKit.Rect(0f, 0f, 1280f, 8f, UiTheme.Accent);
            UiKit.Text("ÚLTIMO REFUGIO", 640f, 70f, 1.5f, UiTheme.Accent, Alignment.Center, true);
            UiKit.Text("Los Santos ha caído", 640f, 150f, 0.5f, UiTheme.Muted, Alignment.Center);
        }

        public static void DrawMain(IReadOnlyList<MenuItem> items, int selected)
        {
            Backdrop();
            float h = 48f + 24f + items.Count * RowH + 56f, x = (1280f - Width) / 2f, y = 215f;
            UiKit.Panel(x, y, Width, h, "Menú principal", "Modo supervivencia");
            float ry = y + 62f;
            for (int i = 0; i < items.Count; i++, ry += RowH)
            {
                var item = items[i];
                bool on = i == selected;
                if (on)
                {
                    UiKit.Rect(x + 10f, ry, Width - 20f, RowH - 4f, Color.FromArgb(40, UiTheme.Accent));
                    UiKit.Rect(x + 10f, ry, 3f, RowH - 4f, UiTheme.Accent);
                }
                UiKit.Text(item.Label, x + 30f, ry + 8f, 0.42f, !item.Enabled ? Color.FromArgb(110, UiTheme.Muted) : on ? UiTheme.Text : UiTheme.Muted);
                UiKit.Text(item.Detail, x + Width - 26f, ry + 13f, 0.3f, UiTheme.Muted, Alignment.Right);
            }
            Hints(x + 20f, y + h - 36f, "Elegir", "Atrás");
        }

        public static void DrawSlots(IReadOnlyList<MenuItem> items, int selected, int top)
        {
            Backdrop();
            int shown = System.Math.Min(VisibleSlots, items.Count - top);
            float h = 48f + 20f + shown * SlotH + 56f, x = (1280f - Width) / 2f, y = 200f;
            UiKit.Panel(x, y, Width, h, "Ver partidas", items.Count + (items.Count == 1 ? " partida" : " partidas"));
            float ry = y + 60f;
            for (int i = top; i < top + shown; i++, ry += SlotH)
            {
                bool on = i == selected;
                if (on)
                {
                    UiKit.Rect(x + 10f, ry, Width - 20f, SlotH - 4f, Color.FromArgb(40, UiTheme.Accent));
                    UiKit.Rect(x + 10f, ry, 3f, SlotH - 4f, UiTheme.Accent);
                }
                UiKit.Text(items[i].Label, x + 30f, ry + 6f, 0.42f, on ? UiTheme.Text : UiTheme.Muted);
                UiKit.Text(items[i].Detail, x + 30f, ry + 32f, 0.3f, UiTheme.Muted);
            }
            if (top > 0) UiKit.Text("▲", x + Width - 24f, y + 58f, 0.3f, UiTheme.Muted, Alignment.Right);
            if (top + shown < items.Count) UiKit.Text("▼", x + Width - 24f, ry - 18f, 0.3f, UiTheme.Muted, Alignment.Right);
            Hints(x + 20f, y + h - 36f, "Abrir", "Atrás");
        }

        public static void DrawActions(string title, IReadOnlyList<MenuItem> items, int selected)
        {
            Backdrop();
            const float w = 520f;
            float h = 48f + 24f + items.Count * RowH + 56f, x = (1280f - w) / 2f, y = 240f;
            UiKit.Panel(x, y, w, h, title, "Partida");
            float ry = y + 62f;
            for (int i = 0; i < items.Count; i++, ry += RowH)
            {
                bool on = i == selected;
                if (on)
                {
                    UiKit.Rect(x + 10f, ry, w - 20f, RowH - 4f, Color.FromArgb(40, UiTheme.Accent));
                    UiKit.Rect(x + 10f, ry, 3f, RowH - 4f, UiTheme.Accent);
                }
                UiKit.Text(items[i].Label, x + 30f, ry + 8f, 0.42f, on ? UiTheme.Text : UiTheme.Muted);
            }
            Hints(x + 20f, y + h - 36f, "Elegir", "Atrás");
        }

        public static void DrawConfirm(string title, float progress)
        {
            Backdrop();
            const float w = 600f, h = 230f;
            float x = (1280f - w) / 2f, y = 240f;
            UiKit.Panel(x, y, w, h, "Borrar " + title, "Confirmar");
            UiKit.Text("Se borra la partida y su mundo. No se puede deshacer.", x + 24f, y + 70f, 0.36f, UiTheme.Text);
            UiKit.Text("Mantén " + InputGlyphs.Accept + " para confirmar", x + 24f, y + 108f, 0.36f, UiTheme.Muted);
            UiKit.Bar(x + 24f, y + 140f, w - 48f, 14f, progress, UiTheme.Bad);
            float kx = x + 24f;
            kx += UiKit.Hint(InputGlyphs.Accept, "Mantener: borrar", kx, y + h - 40f);
            UiKit.Hint(InputGlyphs.Cancel, "Cancelar", kx, y + h - 40f);
        }

        public static void DrawControls()
        {
            Backdrop();
            GameMenuView.DrawHelp(ControlsHelp.Lines);
        }

        private static void Hints(float x, float y, string accept, string cancel)
        {
            x += UiKit.Hint(InputGlyphs.Navigate, "Moverse", x, y, InputGlyphs.Pad ? "dpad" : null);
            x += UiKit.Hint(InputGlyphs.Accept, accept, x, y);
            UiKit.Hint(InputGlyphs.Cancel, cancel, x, y);
        }
    }
}
