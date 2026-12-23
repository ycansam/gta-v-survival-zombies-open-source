using System.Collections.Generic;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Menus
{
    /// <summary>Recuadro con filas seleccionables, manejado con cruceta o flechas.</summary>
    internal sealed class Panel
    {
        private const float Left = 380f, Width = 520f, Row = 30f;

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
            float height = 60f + rows.Count * Row + footer.Count * 22f + 12f, top = (720f - height) / 2f;
            UiKit.Panel(left, top, Width, height, title);
            float y = top + 56f;
            for (int i = 0; i < rows.Count; i++, y += Row)
            {
                if (Pointer.Hover(left + 10f, y, Width - 20f, Row)) Selected = i;
                if (Pointer.Click(left + 10f, y, Width - 20f, Row)) Selected = i;
                bool on = i == (highlight ?? Selected);
                if (on)
                {
                    UiKit.Rect(left + 10f, y, Width - 20f, Row - 2f, UiTheme.Slot);
                    UiKit.Rect(left + 10f, y, 4f, Row - 2f, UiTheme.Accent);
                }
                UiKit.Text((on ? "> " : "") + rows[i], left + 22f, y + 2f, 0.37f, on ? UiTheme.Accent : UiTheme.Text);
            }
            foreach (var line in footer)
            {
                UiKit.Text(line, left + 20f, y + 6f, 0.32f, UiTheme.Muted);
                y += 22f;
            }
        }

        private static bool Pressed(GTA.Control control) => Pointer.JustPressed(control);
    }
}
