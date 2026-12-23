using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Bag
{
    /// <summary>
    /// Lo que lleva un cadáver, en una rejilla pequeña de casillas: se elige qué coger.
    /// Lo no cogido se queda en el cuerpo (no cae al suelo). Cruceta: elegir · Aceptar: coger · Y: coger todo · Atrás: cerrar.
    /// </summary>
    internal sealed class CorpseMenu
    {
        private const float X = 380f, Y = 170f, W = 520f, H = 360f, Cell = 56f, Gap = 10f;
        private const int Cols = 4, Rows = 2;

        private readonly Backpack _backpack;
        private readonly Inventory _inventory;
        private readonly Func<ItemStack, bool> _special;
        private readonly Func<ItemStack, bool> _canTakeAll;
        private readonly List<LootEntry> _entries = new List<LootEntry>();
        private Action<List<LootEntry>> _onClose;
        private int _selected, _firstRow, _messageUntil;
        private string _message;

        /// <param name="special">Objetos que no van a la rejilla (prendas): devuelve verdadero si los ha cogido.</param>
        public CorpseMenu(Backpack backpack, Inventory inventory, Func<ItemStack, bool> special, Func<ItemStack, bool> canTakeAll)
        {
            _backpack = backpack;
            _inventory = inventory;
            _special = special;
            _canTakeAll = canTakeAll;
        }

        public bool IsOpen { get; private set; }

        /// <param name="onClose">Recibe lo que queda sin coger, para devolverlo al cadáver.</param>
        public void Open(IEnumerable<LootEntry> entries, Action<List<LootEntry>> onClose)
        {
            _entries.Clear();
            _entries.AddRange(entries);
            _onClose = onClose;
            _selected = _firstRow = 0;
            _message = null;
            _messageUntil = 0;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("cadáver: abrir");
            IsOpen = true;
        }

        public void Update(Ped player)
        {
            if (!IsOpen) return;
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            if (_entries.Count > 0)
            {
                if (Pressed(GTA.Control.FrontendLeft)) _selected--;
                if (Pressed(GTA.Control.FrontendRight)) _selected++;
                if (Pressed(GTA.Control.FrontendUp)) _selected -= Cols;
                if (Pressed(GTA.Control.FrontendDown)) _selected += Cols;
                _selected = Math.Max(0, Math.Min(_selected, _entries.Count - 1));
                int row = _selected / Cols;
                if (row < _firstRow) _firstRow = row;
                if (row >= _firstRow + Rows) _firstRow = row - Rows + 1;
            }
            Draw(player);
            if (Pressed(GTA.Control.FrontendCancel)) { Close(); return; }
            if (Pressed(GTA.Control.FrontendAccept) && _entries.Count > 0) Take(_selected, player);
            else if (Pressed(GTA.Control.FrontendY)) TakeAll(player);
            if (_entries.Count == 0) Close();
        }

        private void Take(int index, Ped player)
        {
            var entry = _entries[index];
            if (entry.Weapon.HasValue)
            {
                player.Weapons.Give(entry.Weapon.Value, entry.Ammo, false, true);
                UltimoRefugio.Weapons.WeaponWear.Set((uint)entry.Weapon.Value, entry.Condition);
            }
            else if (!_special(entry.Stack) && !_inventory.Slots.TryAdd(entry.Stack))
            {
                Say("No te cabe: tira algo o usa una mochila mayor.");
                return;
            }
            _entries.RemoveAt(index);
        }

        private void TakeAll(Ped player)
        {
            for (int i = 0; i < _entries.Count;)
            {
                if (_entries[i].Stack != null && !_canTakeAll(_entries[i].Stack)) { i++; continue; }
                int before = _entries.Count;
                Take(i, player);
                if (_entries.Count == before) i++;
            }
        }

        public void Close()
        {
            IsOpen = false;
            var rest = _entries.ToList();
            _entries.Clear();
            UltimoRefugio.Diagnostics.Breadcrumb.Step("cadáver: cerrar, quedan " + rest.Count);
            _onClose?.Invoke(rest);
            if (rest.Count > 0) Notification.Show("Lo demás se queda en el cadáver.");
        }

        private void Draw(Ped player)
        {
            UiKit.Panel(X, Y, W, H, "CADÁVER", $"{_entries.Count} objetos");
            float gridW = Cols * Cell + (Cols - 1) * Gap;
            UiKit.Box(X + 14f, Y + 62f, gridW + 28f, 216f, "Contenido");
            float gx = X + 28f, gy = Y + 92f;
            for (int i = 0; i < Cols * Rows; i++)
            {
                int index = _firstRow * Cols + i;
                float x = gx + i % Cols * (Cell + Gap), y = gy + i / Cols * (Cell + Gap);
                if (index >= _entries.Count) { UiKit.Slot(x, y, Cell, false, false, null, true); continue; }
                if (Pointer.Hover(x, y, Cell, Cell) || Pointer.Click(x, y, Cell, Cell)) _selected = index;
                var entry = _entries[index];
                UiKit.Slot(x, y, Cell, index == _selected, false, RarityInfo.Color(entry.Rarity), false);
                ItemGlyphs.Icon(entry.Icon, entry.Category, x + 8f, y + 8f, Cell - 16f, UiTheme.Text);
                if (entry.Count > 1) UiKit.Text("x" + entry.Count, x + Cell - 4f, y + Cell - 18f, 0.28f, UiTheme.Text, Alignment.Right);
            }
            if (_entries.Count == 0) UiKit.Text("Vacío", gx, gy + 2 * (Cell + Gap) + 6f, 0.36f, UiTheme.Muted);
            else if (_entries.Count > Cols * Rows)
                UiKit.Text($"Fila {_firstRow + 1}/{(_entries.Count + Cols - 1) / Cols}", gx, gy + 2 * (Cell + Gap) + 6f, 0.28f, UiTheme.Muted);
            DrawSide(player, X + gridW + 56f, W - gridW - 70f);
            if (Game.GameTime < _messageUntil) UiKit.Text(_message, X + 24f, Y + H - 66f, 0.32f, UiTheme.Accent);
            float hx = X + 20f, hy = Y + H - 34f;
            hx += UiKit.Hint(InputGlyphs.Accept, "Coger", hx, hy);
            hx += UiKit.Hint(InputGlyphs.Split, "Coger todo", hx, hy);
            UiKit.Hint(InputGlyphs.Cancel, "Cerrar", hx, hy);
        }

        private void DrawSide(Ped player, float x, float w)
        {
            UiKit.Box(x, Y + 62f, w, 216f, "Seleccionado");
            if (_entries.Count > 0)
            {
                var entry = _entries[_selected];
                SelectedName.Draw(X, Y - 84f, W, 78f, entry.Name, RarityInfo.Color(entry.Rarity), RarityInfo.Name(entry.Rarity),
                    entry.Count > 1 ? "x" + entry.Count : null);
                if (entry.Weight > 0f) UiKit.Text($"Peso {entry.Weight:0.##} kg", x + 12f, Y + 96f, 0.34f, UiTheme.Text);
                UiKit.Text(entry.Detail, x + 12f, Y + 124f, 0.3f, UiTheme.Muted);
            }
            float fraction = _backpack.MaxWeight <= 0f ? 0f : _backpack.Weight / _backpack.MaxWeight;
            UiKit.Text($"{_backpack.Weight:0.#} / {_backpack.MaxWeight:0.#} kg", x + 12f, Y + 206f, 0.3f, UiTheme.Text);
            UiKit.Bar(x + 12f, Y + 230f, w - 24f, 5f, fraction, fraction > 0.9f ? UiTheme.Bad : UiTheme.Accent);
            UiKit.Text($"{_backpack.Free(player)} huecos libres", x + 12f, Y + 244f, 0.28f, UiTheme.Muted);
        }

        private void Say(string text)
        {
            _message = text;
            _messageUntil = Game.GameTime + 2500;
        }

        private static bool Pressed(GTA.Control control) =>
            UltimoRefugio.Ui.Pointer.JustPressed(control);
    }
}
