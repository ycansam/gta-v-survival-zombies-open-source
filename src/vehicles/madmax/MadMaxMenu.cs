using System;
using System.Drawing;
using GTA;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Pantalla de compra del taller: lista de vehículos a la izquierda; a la derecha el coste en materiales con un tick de lo que ya se tiene.</summary>
    internal sealed class MadMaxMenu
    {
        private const float X = 250f, Y = 90f, W = 780f, H = 520f, Row = 28f, ListW = 360f;
        private const int Visible = 13;

        private readonly MadMaxShop _shop;
        private readonly Func<bool> _buy;
        private int _index, _top, _openedFrame, _closedFrame = -100;

        /// <param name="buy">Compra el elegido (ver <see cref="Selected"/>); devuelve falso si no se pudo.</param>
        public MadMaxMenu(MadMaxShop shop, Func<bool> buy)
        {
            _shop = shop;
            _buy = buy;
        }

        public bool IsOpen { get; private set; }
        public bool Busy => IsOpen || Game.FrameCount - _closedFrame < 8;

        public MadMaxEntry Selected => _shop.Available.Count == 0 ? null : _shop.Available[Math.Min(_index, _shop.Available.Count - 1)];

        public void Open()
        {
            IsOpen = true;
            _openedFrame = Game.FrameCount;
        }

        public void Close()
        {
            IsOpen = false;
            _closedFrame = Game.FrameCount;
        }

        public void Update()
        {
            if (!IsOpen) return;
            var list = _shop.Available;
            Draw(list);
            if (Game.FrameCount == _openedFrame || list.Count == 0) { if (list.Count == 0 && Pressed(GTA.Control.FrontendCancel)) Close(); return; }
            if (Pressed(GTA.Control.FrontendCancel)) { Close(); return; }
            if (Pressed(GTA.Control.FrontendUp)) _index = (_index + list.Count - 1) % list.Count;
            else if (Pressed(GTA.Control.FrontendDown)) _index = (_index + 1) % list.Count;
            else if (Pressed(GTA.Control.FrontendAccept)) { if (_buy()) Close(); }
            if (_index < _top) _top = _index;
            if (_index >= _top + Visible) _top = _index - Visible + 1;
        }

        private void Draw(System.Collections.Generic.IReadOnlyList<MadMaxEntry> list)
        {
            UiKit.Panel(X, Y, W, H, "TALLER MAD MAX", "Vehículos apocalípticos");
            if (list.Count == 0) { UiKit.Text("Ningún modelo disponible en esta versión del juego.", X + 24f, Y + 70f, 0.36f, UiTheme.Muted); return; }
            float listY = Y + 62f;
            for (int i = 0; i < Visible && _top + i < list.Count; i++)
            {
                int n = _top + i;
                float y = listY + i * Row;
                if (Pointer.Hover(X + 12f, y, ListW, Row - 2f) || Pointer.Click(X + 12f, y, ListW, Row - 2f)) _index = n;
                bool sel = n == _index, can = _shop.CanPay(list[n]);
                if (sel) UiKit.Rect(X + 12f, y, ListW, Row - 2f, Color.FromArgb(70, UiTheme.Accent));
                UiKit.Text(_shop.NameOf(list[n]), X + 22f, y + 5f, 0.34f, sel ? UiTheme.Accent : can ? UiTheme.Text : UiTheme.Muted);
            }
            var entry = Selected;
            float rx = X + ListW + 40f;
            UiKit.Box(rx - 12f, listY, W - ListW - 52f, 330f, "Coste en materiales");
            UiKit.Text(_shop.NameOf(entry), rx, listY + 30f, 0.46f, UiTheme.Text, bold: true);
            float ly = listY + 78f;
            foreach (var line in _shop.Lines(entry))
            {
                var color = line.Met ? UiTheme.Good : UiTheme.Bad;
                UiKit.Rect(rx, ly + 3f, 16f, 16f, color);
                if (!line.Met) UiKit.Rect(rx + 2f, ly + 5f, 12f, 12f, UiTheme.Panel2);
                else UiKit.Text("v", rx + 8f, ly + 1f, 0.3f, UiTheme.Panel2, Alignment.Center, true);
                UiKit.Text(line.Name, rx + 26f, ly, 0.34f, UiTheme.Text);
                UiKit.Text($"{line.InBag + line.InCar}/{line.Need}", rx + W - ListW - 82f, ly, 0.34f, color, Alignment.Right);
                ly += 30f;
            }
            UiKit.Text("Cuenta mochila y maletero/interior de tu coche.", rx, listY + 290f, 0.28f, UiTheme.Muted);
            float hx = X + 24f, hy = Y + H - 34f;
            hx += UiKit.Hint(InputGlyphs.Accept, "Comprar", hx, hy);
            UiKit.Hint(InputGlyphs.Cancel, "Cerrar", hx, hy);
        }

        private static bool Pressed(GTA.Control control) =>
            UltimoRefugio.Ui.Pointer.JustPressed(control);
    }
}
