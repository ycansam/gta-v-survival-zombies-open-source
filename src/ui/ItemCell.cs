using System.Collections.Generic;
using System.Drawing;
using GTA.UI;
using UltimoRefugio.Bag;
using UltimoRefugio.Items;

namespace UltimoRefugio.Ui
{
    /// <summary>
    /// La casilla de un objeto en cualquier rejilla: icono arriba y el nombre debajo, grande; la cantidad, y la rareza y el
    /// estado escritos además de coloreados. El icono (imagen) no solapa ningún texto.
    /// </summary>
    internal static class ItemCell
    {
        public const float W = 108f, H = 94f;
        private const float IconSize = 44f;
        private const int LineChars = 16;
        private static readonly Dictionary<(string, int), List<string>> Wrapped = new Dictionary<(string, int), List<string>>();
        private static readonly string[] Tags = { "", "P.COMÚN", "RARO", "MUY RARO", "ÉPICO", "LEYENDA" };

        public static void Draw(float x, float y, bool selected, bool lifted, bool empty, string name = null, string icon = null,
            ItemCategory category = default(ItemCategory), Rarity rarity = default(Rarity), int count = 0, string state = null, string mark = null)
        {
            UiKit.Rect(x, y, W, H, empty ? UiTheme.SlotEmpty : UiTheme.Slot);
            if (selected || lifted || mark != null) Frame(x, y, selected ? UiTheme.Accent : lifted ? UiTheme.Lifted : UiTheme.Good);
            if (empty) return;
            var color = RarityInfo.Color(rarity);
            UiKit.Rect(x, y + H - 4f, W, 4f, color);
            ItemGlyphs.Icon(icon, category, x + (W - IconSize) / 2f, y + 6f, IconSize, UiTheme.Text);
            if (rarity != Rarity.Common) UiKit.Text(Tags[(int)rarity], x + 4f, y + 2f, 0.2f, color);
            if (mark != null) UiKit.Text(mark, x + 4f, y + 30f, 0.22f, UiTheme.Good, bold: true);
            if (state != null) UiKit.Text(state.ToUpperInvariant(), x + 4f, y + 14f, 0.2f, UiTheme.Bad);
            if (count > 1) UiKit.Text("x" + count, x + W - 4f, y + 2f, 0.34f, UiTheme.Accent, Alignment.Right, true);
            // Con el texto ampliado caben menos letras por línea.
            var lines = Lines(name, (int)(LineChars / UiKit.Canvas.TextScale));
            float top = y + (lines.Count > 1 ? 52f : 62f);
            for (int i = 0; i < lines.Count; i++)
                UiKit.Text(lines[i], x + W / 2f, top + i * 17f, 0.29f, selected ? UiTheme.Accent : UiTheme.Text, Alignment.Center);
        }

        private static void Frame(float x, float y, Color color)
        {
            UiKit.Rect(x, y, W, 3f, color);
            UiKit.Rect(x, y + H - 3f, W, 3f, color);
            UiKit.Rect(x, y, 3f, H, color);
            UiKit.Rect(x + W - 3f, y, 3f, H, color);
        }

        private static List<string> Lines(string name, int chars)
        {
            if (!Wrapped.TryGetValue((name ?? "", chars), out var lines)) Wrapped[(name ?? "", chars)] = lines = Wrap(name, chars);
            return lines;
        }

        // Dos líneas como mucho, partiendo por palabras; lo que no quepa acaba en «…».
        private static List<string> Wrap(string name, int chars)
        {
            var lines = new List<string>();
            foreach (var word in (name ?? "").Split(' '))
            {
                if (lines.Count > 0 && lines[lines.Count - 1].Length + 1 + word.Length <= chars) lines[lines.Count - 1] += " " + word;
                else lines.Add(word);
            }
            if (lines.Count > 2)
            {
                lines.RemoveRange(2, lines.Count - 2);
                lines[1] += "…";
            }
            for (int i = 0; i < lines.Count; i++)
                if (lines[i].Length > chars + 1) lines[i] = lines[i].Substring(0, chars) + "…";
            return lines;
        }
    }
}
