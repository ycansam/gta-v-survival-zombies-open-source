using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Native;
using GTA.UI;

namespace UltimoRefugio.Ui
{
    /// <summary>Una línea del desplegable: texto, atajo opcional y, si no se puede, el motivo.</summary>
    internal sealed class DropdownOption
    {
        public string Id, Text, Shortcut, Reason;

        public bool Enabled => Reason == null;
    }

    /// <summary>
    /// Lista de opciones anclada junto a un elemento. Flechas o cruceta mueven, Aceptar elige y Atrás cierra solo el
    /// desplegable (consume esa pulsación). Solo dibuja y decide la pulsación; qué hace cada opción lo decide quien lo abre.
    /// </summary>
    internal sealed class DropdownMenu
    {
        private const float Width = 250f, Row = 30f, Head = 34f;

        private List<DropdownOption> _options = new List<DropdownOption>();
        private string _title = "";
        private float _x, _y;
        private int _index;
        private bool _occluding;

        public bool IsOpen { get; private set; }

        /// <summary>Se abre junto a la casilla (x, y, tamaño): a su derecha o, si no cabe, a su izquierda.</summary>
        public void Open(string title, List<DropdownOption> options, float cellX, float cellY, float cellSize)
        {
            _title = title;
            _options = options;
            _index = 0;
            IsOpen = options.Count > 0;
            if (IsOpen) InputFocus.Push(this); else InputFocus.Pop(this);
            float height = Head + options.Count * Row + 8f;
            float x = cellX + cellSize + 10f + Width > 1270f ? cellX - 10f - Width : cellX + cellSize + 10f;
            _x = Math.Max(10f, Math.Min(x, 1270f - Width));
            // Abajo queda libre la tira de controles (y 698) y la línea del motivo bajo la caja.
            _y = Math.Max(10f, Math.Min(cellY, 690f - 22f - height));
            if (IsOpen) { _occluding = true; UiKit.Occluder = new RectangleF(_x - 8f, _y - 8f, Width + 16f, height + 40f); }
            else ReleaseOccluder();
        }

        private void ReleaseOccluder()
        {
            if (!_occluding) return;
            _occluding = false;
            UiKit.Occluder = RectangleF.Empty;
        }

        public void Close()
        {
            ReleaseOccluder();
            IsOpen = false;
            InputFocus.Pop(this);
        }

        /// <summary>Procesa la entrada y dibuja. Devuelve la opción elegida (activa o no) o nulo.</summary>
        public DropdownOption Update()
        {
            if (!IsOpen) return null;
            InputFocus.BlockGame();
            PointAtOptions();
            if (!IsOpen) return null;
            UiKit.Layer(UiKit.OverlayLayer);
            try { Draw(); } finally { UiKit.Layer(UiKit.BaseLayer); }
            if (Pressed(GTA.Control.FrontendCancel)) { Close(); return null; }
            if (Pressed(GTA.Control.FrontendUp)) _index = (_index + _options.Count - 1) % _options.Count;
            else if (Pressed(GTA.Control.FrontendDown)) _index = (_index + 1) % _options.Count;
            else if (Pressed(GTA.Control.FrontendAccept)) return _options[_index];
            return null;
        }

        // El ratón: pasar encima elige, clic acepta (como Aceptar) y un clic fuera cierra solo el desplegable.
        private void PointAtOptions()
        {
            float height = Head + _options.Count * Row + 8f;
            for (int i = 0; i < _options.Count; i++)
            {
                float y = _y + Head + i * Row;
                if (Pointer.Hover(_x + 6f, y, Width - 12f, Row - 2f, true)) _index = i;
                if (Pointer.Click(_x + 6f, y, Width - 12f, Row - 2f, true)) _index = i;
            }
            if (Pointer.LeftClicked && !Pointer.Over(_x, _y, Width, height, true) && Pointer.ClickAnywhereTop()) Close();
        }

        private void Draw()
        {
            float height = Head + _options.Count * Row + 8f;
            for (int i = 3; i >= 1; i--) UiKit.Rect(_x - i * 2f, _y - i * 2f + 6f, Width + i * 4f, height + i * 4f, Color.FromArgb(28, 0, 0, 0));
            UiKit.Box(_x, _y, Width, height, _title);
            UiKit.Rect(_x, _y, 3f, height, UiTheme.Accent);
            for (int i = 0; i < _options.Count; i++)
            {
                var o = _options[i];
                float y = _y + Head + i * Row;
                if (i == _index) UiKit.Rect(_x + 6f, y, Width - 12f, Row - 2f, Color.FromArgb(70, UiTheme.Accent));
                var color = !o.Enabled ? Color.FromArgb(120, UiTheme.Muted) : i == _index ? UiTheme.Accent : UiTheme.Text;
                UiKit.Text(o.Text, _x + 16f, y + 5f, 0.34f, color);
                if (o.Shortcut != null) UiKit.Text(o.Shortcut, _x + Width - 14f, y + 6f, 0.28f, UiTheme.Muted, Alignment.Right);
            }
            var selected = _options[_index];
            if (!selected.Enabled) UiKit.Text(selected.Reason, _x + 16f, _y + height + 4f, 0.3f, UiTheme.Bad);
        }

        private static bool Pressed(GTA.Control control) =>
            UltimoRefugio.Ui.Pointer.JustPressed(control);
    }
}
