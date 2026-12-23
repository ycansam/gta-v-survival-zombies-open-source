using System.Drawing;
using GTA.UI;

namespace UltimoRefugio.Ui
{
    /// <summary>
    /// Rótulo del objeto elegido: fondo grafito oscuro sólido, nombre grande en blanco y negrita, y la rareza con su color y su texto.
    /// Solo usa rectángulos y texto: quien llama no debe poner imágenes debajo (se pintarían encima).
    /// </summary>
    internal static class SelectedName
    {
        private const float MaxScale = 0.72f, MinScale = 0.52f, Pad = 18f;
        private static readonly Color Back = Color.FromArgb(255, 24, 26, 31);

        /// <param name="rarity">Color de la rareza; nulo en huecos vacíos.</param>
        /// <param name="extra">Cantidad u otros datos, a la derecha de la segunda línea.</param>
        public static void Draw(float x, float y, float w, float h, string name, Color? rarity = null, string rarityName = null, string extra = null)
        {
            var mark = rarity ?? UiTheme.Muted;
            UiKit.Rect(x, y, w, h, Back);
            UiKit.Rect(x, y, 6f, h, mark);
            UiKit.Rect(x + 6f, y + h - 3f, w - 6f, 3f, mark);
            DrawName(name, x + Pad, y + 4f, w - Pad - 8f);
            float line = y + h - 28f;
            if (rarityName != null) UiKit.Text(rarityName.ToUpperInvariant(), x + Pad, line, 0.36f, mark, bold: true);
            if (extra != null)
                UiKit.Text(extra, rarityName != null ? x + w - 12f : x + Pad, line, 0.34f, UiTheme.Text,
                    rarityName != null ? Alignment.Right : Alignment.Left);
        }

        // Encoge el nombre hasta que quepa; si ni así, lo parte en dos líneas.
        private static void DrawName(string name, float x, float y, float width)
        {
            if (string.IsNullOrEmpty(name)) return;
            float needed = Width(name, MaxScale);
            float scale = needed <= width ? MaxScale : MaxScale * width / needed;
            int cut = scale < MinScale ? MiddleSpace(name) : -1;
            if (cut < 0) { UiKit.Text(name, x, y, scale, Color.White, bold: true); return; }
            UiKit.Text(name.Substring(0, cut), x, y, MinScale, Color.White, bold: true);
            UiKit.Text(name.Substring(cut + 1), x, y + 36f, MinScale, Color.White, bold: true);
        }

        private static readonly System.Collections.Generic.Dictionary<(string, float, float), float> Widths =
            new System.Collections.Generic.Dictionary<(string, float, float), float>();

        private static float Width(string text, float scale)
        {
            var key = (text, scale, UiKit.Canvas.TextScale);
            if (Widths.TryGetValue(key, out float known)) return known;
            // Mismo fallo de la lista compartida de texto que en UiKit.Text.
            try { return Widths[key] = new TextElement(text, PointF.Empty, scale, Color.White, GTA.UI.Font.ChaletComprimeCologne).Width * UiKit.Canvas.TextScale; }
            catch (System.InvalidOperationException) { return 0f; }
        }

        private static int MiddleSpace(string text)
        {
            int best = -1;
            for (int i = 0; i < text.Length; i++)
                if (text[i] == ' ' && (best < 0 || System.Math.Abs(i - text.Length / 2) < System.Math.Abs(best - text.Length / 2))) best = i;
            return best;
        }
    }
}
