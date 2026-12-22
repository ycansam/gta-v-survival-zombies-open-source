using System.Collections.Generic;
using System.Drawing;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Menus
{
    /// <summary>Recuadro con filas seleccionables, manejado con cruceta o flechas.</summary>
    internal sealed class Panel
    {
        private const float Left = 380f, Width = 520f, Row = 28f;

        public int Selected { get; private set; }

        public void Reset() => Selected = 0;

        public void Select(int row) => Selected = row;

        /// <summary>Por si la lista se ha acortado.</summary>
        public void Clamp(int rows) => Selected = System.Math.Min(Selected, rows - 1);

        /// <summary>Devuelve -1 o 1 si se pulsa izquierda o derecha.</summary>
        public int Navigate(int rows)
        {
            if (Pressed(GTA.Control.FrontendUp)) Selected = (Selected + rows - 1) % rows;
            if (Pressed(GTA.Control.FrontendDown)) Selected = (Selected + 1) % rows;
            return Pressed(GTA.Control.FrontendLeft) ? -1 : Pressed(GTA.Control.FrontendRight) ? 1 : 0;
        }

        public static bool Accepted => Pressed(GTA.Control.FrontendAccept);

        public static bool Cancelled => Pressed(GTA.Control.FrontendCancel);

        public void Draw(string title, IReadOnlyList<string> rows, IReadOnlyList<string> footer, float left = Left, int? highlight = null)
        {
            float height = 56f + rows.Count * Row + footer.Count * 22f + 12f, top = (720f - height) / 2f;
            Rect(left, top, Width, height, Color.FromArgb(215, 0, 0, 0));
            Text(title, left + 20f, top + 10f, 0.55f, Color.White);
            float y = top + 52f;
            for (int i = 0; i < rows.Count; i++, y += Row)
            {
                if (Pointer.Hover(left + 10f, y, Width - 20f, Row)) Selected = i;
                if (Pointer.Click(left + 10f, y, Width - 20f, Row)) Selected = i;
                if (i == (highlight ?? Selected)) Rect(left + 10f, y, Width - 20f, Row, Color.FromArgb(200, 200, 60, 40));
                Text(rows[i], left + 20f, y + 2f, 0.35f, Color.White);
            }
            foreach (var line in footer)
            {
                Text(line, left + 20f, y + 4f, 0.3f, Color.LightGray);
                y += 22f;
            }
        }

        private static bool Pressed(GTA.Control control) => Pointer.JustPressed(control);

        private static void Text(string text, float x, float y, float scale, Color color) =>
            new TextElement(text, new PointF(x, y), scale, color).Draw();

        private static void Rect(float x, float y, float width, float height, Color c) =>
            Function.Call(Hash.DRAW_RECT, (x + width / 2f) / 1280f, (y + height / 2f) / 720f,
                width / 1280f, height / 720f, c.R, c.G, c.B, c.A);
    }
}
