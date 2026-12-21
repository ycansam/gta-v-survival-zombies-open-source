using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.UI;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Refuges
{
    /// <summary>Panel con el coste del refugio: tick verde o aspa roja por material y de dónde sale lo que se tiene.</summary>
    internal sealed class RefugeRequirementsPanel
    {
        private const float Width = 330f, RowH = 26f, X = 40f, Y = 220f;
        private const int FlashMs = 5000;
        private int _until;

        /// <summary>Mantiene el panel visible unos segundos (tras un intento fallido).</summary>
        public void Flash() => _until = Game.GameTime + FlashMs;

        public bool Active => Game.GameTime < _until;

        public void Draw(IList<MaterialLine> lines)
        {
            float height = 64f + lines.Count * RowH + 30f;
            UiKit.Panel(X, Y, Width, height, "Para quedarte el refugio", null);
            float y = Y + 60f;
            bool all = true;
            foreach (var line in lines)
            {
                all &= line.Met;
                var color = line.Met ? UiTheme.Good : UiTheme.Bad;
                UiKit.Text(line.Met ? "OK" : "X", X + 20f, y, 0.36f, color, Alignment.Left, true);
                UiKit.Text(line.Name, X + 56f, y, 0.36f, UiTheme.Text);
                string have = $"{line.InBag + line.InCar}/{line.Need}";
                UiKit.Text(have, X + Width - 20f, y, 0.36f, color, Alignment.Right, true);
                string source = line.InCar > 0 ? $"mochila {line.InBag}  coche {line.InCar}" : $"mochila {line.InBag}";
                UiKit.Text(source, X + 56f, y + 13f, 0.24f, UiTheme.Muted);
                y += RowH;
            }
            UiKit.Text(all ? "Tienes todo lo necesario." : "Faltan materiales: no puedes quedarte aquí.", X + 20f, y + 6f, 0.3f,
                all ? UiTheme.Good : UiTheme.Bad);
        }
    }
}
