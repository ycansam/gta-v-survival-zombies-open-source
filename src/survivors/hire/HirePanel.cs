using System.Collections.Generic;
using GTA.UI;
using UltimoRefugio.Refuges;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Survivors.Hire
{
    /// <summary>Panel con el coste de contratar: tick o aspa por material, lo que se tiene y de dónde sale.</summary>
    internal static class HirePanel
    {
        private const float Width = 330f, RowH = 26f, X = 40f, Y = 220f;

        public static void Draw(string title, IList<MaterialLine> lines)
        {
            float height = 64f + lines.Count * RowH + 30f;
            UiKit.Layer(UiKit.OverlayLayer);
            try
            {
                UiKit.Panel(X, Y, Width, height, title, null);
                float y = Y + 60f;
                bool all = true;
                foreach (var line in lines)
                {
                    all &= line.Met;
                    var color = line.Met ? UiTheme.Good : UiTheme.Bad;
                    UiKit.Text(line.Met ? "OK" : "X", X + 20f, y, 0.36f, color, Alignment.Left, true);
                    UiKit.Text(line.Name, X + 56f, y, 0.36f, UiTheme.Text);
                    UiKit.Text($"{line.InBag + line.InCar}/{line.Need}", X + Width - 20f, y, 0.36f, color, Alignment.Right, true);
                    string source = line.InCar > 0 ? $"mochila {line.InBag}  coche {line.InCar}" : $"mochila {line.InBag}";
                    UiKit.Text(source, X + 56f, y + 13f, 0.24f, UiTheme.Muted);
                    y += RowH;
                }
                UiKit.Text(all ? "Tienes todo lo necesario." : "Faltan materiales: no puedes contratar.", X + 20f, y + 6f, 0.3f,
                    all ? UiTheme.Good : UiTheme.Bad);
            }
            finally { UiKit.Layer(UiKit.BaseLayer); }
        }
    }
}
