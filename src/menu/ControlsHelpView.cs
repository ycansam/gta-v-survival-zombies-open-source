using System.Drawing;
using GTA.UI;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Menus
{
    /// <summary>Dibuja la ayuda de controles: panel con tarjetas por categoría (4 x 2), keycaps o glifos de mando a la derecha de cada acción.</summary>
    internal static class ControlsHelpView
    {
        private const float PanelW = 1160f, PanelH = 620f, Gap = 14f, RowH = 26f, HeadH = 34f;

        public static void Draw()
        {
            float x = (1280f - PanelW) / 2f, y = (720f - PanelH) / 2f;
            UiKit.Panel(x, y, PanelW, PanelH, "Ayuda de controles", InputGlyphs.Pad ? "Mando" : "Teclado");
            var cards = ControlsHelp.Cards;
            float top = y + 48f + Gap, bottom = y + PanelH - 44f;
            float cw = (PanelW - Gap * 5f) / 4f, ch = (bottom - top - Gap) / 2f;
            for (int i = 0; i < cards.Length; i++)
                DrawCard(cards[i], x + Gap + (i % 4) * (cw + Gap), top + (i / 4) * (ch + Gap), cw, ch);
            UiKit.Hint(InputGlyphs.Cancel, "Volver", x + 20f, y + PanelH - 34f);
        }

        private static void DrawCard(HelpCard card, float x, float y, float w, float h)
        {
            UiKit.Rect(x, y, w, h, UiTheme.Panel2);
            UiKit.Rect(x, y, w, 1f, UiTheme.Line);
            UiKit.Rect(x, y, 3f, HeadH, UiTheme.Accent);
            UiKit.Text(card.Title.ToUpperInvariant(), x + 14f, y + 7f, 0.4f, UiTheme.Accent, bold: true);
            UiKit.Rect(x + 12f, y + HeadH, w - 24f, 1f, UiTheme.Line);
            float ry = y + HeadH + 10f, right = x + w - 14f;
            foreach (var row in card.Rows)
            {
                if (row.Note)
                {
                    UiKit.Text(row.Action, x + 14f, ry + 3f, 0.28f, UiTheme.Muted);
                }
                else
                {
                    UiKit.Text(row.Action, x + 14f, ry + 3f, 0.3f, UiTheme.Text);
                    if (row.Dot.HasValue) UiKit.Rect(right - 14f, ry + 4f, 14f, 14f, row.Dot.Value);
                    else KeyCap.DrawRight(row.Glyphs, right, ry);
                }
                ry += RowH;
            }
        }
    }
}
