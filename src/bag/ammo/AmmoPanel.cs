using System.Collections.Generic;
using GTA.UI;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Bag
{
    /// <summary>Dibuja en la ficha las líneas de <see cref="AmmoCard"/> sin salirse de la caja.</summary>
    internal static class AmmoPanel
    {
        private const int LineChars = 36;

        /// <summary>Letras por línea: con el texto ampliado caben menos.</summary>
        public static int Chars => (int)(LineChars / UiKit.Canvas.TextScale);

        public static void Draw(List<AmmoLine> lines, float x, float y, float width, float bottom)
        {
            UiKit.Rect(x, y - 4f, width, 2f, UiTheme.Accent);
            foreach (var line in lines)
            {
                float height = line.Kind == AmmoLineKind.Note ? 19f : 22f;
                if (y + height > bottom) return;
                if (line.Kind == AmmoLineKind.Title) UiKit.Text(line.Text, x, y, 0.32f, UiTheme.Accent, bold: true);
                else if (line.Kind == AmmoLineKind.Note) UiKit.Text(line.Text, x, y, 0.29f, UiTheme.Muted);
                else
                {
                    UiKit.Text(line.Text, x, y, 0.31f, UiTheme.Muted);
                    UiKit.Text(line.Value, x + width, y, 0.33f, UiTheme.Text, Alignment.Right);
                }
                y += height;
            }
        }
    }
}
