using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;
using UltimoRefugio.Spawning;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Bag
{
    /// <summary>
    /// Lo que hay en un cadáver, un vehículo o una caja: se elige qué coger. Lo que no se coge se queda en el suelo.
    /// Arriba/abajo: elegir · Aceptar: coger · Y: coger todo · Atrás: cerrar.
    /// </summary>
    internal sealed class LootMenu
    {
        private const float X = 300f, Y = 110f, W = 680f, H = 500f, RowH = 54f;
        private const int Rows = 6;

        private readonly Backpack _backpack;
        private readonly Inventory _inventory;
        private readonly WorldItems _world;
        private readonly Func<ItemStack, bool> _special;
        private readonly Func<ItemStack, bool> _canTakeAll;
        private readonly List<LootEntry> _entries = new List<LootEntry>();
        private string _title;
        private Vector3 _spot;
        private Action<List<LootEntry>> _onClose;
        private int _selected, _first, _messageUntil;
        private string _message;

        /// <param name="special">Objetos que no van a la rejilla (prendas): devuelve verdadero si los ha cogido.</param>
        public LootMenu(Backpack backpack, Inventory inventory, WorldItems world, Func<ItemStack, bool> special, Func<ItemStack, bool> canTakeAll)
        {
            _backpack = backpack;
            _inventory = inventory;
            _world = world;
            _special = special;
            _canTakeAll = canTakeAll;
        }

        public bool IsOpen { get; private set; }

        /// <param name="onClose">Recibe lo que queda sin coger (armas de un cuerpo, p. ej., para devolverlas a él).</param>
        public void Open(string title, Vector3 spot, IEnumerable<LootEntry> entries, string note = null, Action<List<LootEntry>> onClose = null)
        {
            _entries.Clear();
            _entries.AddRange(entries);
            _title = title;
            _spot = spot;
            _onClose = onClose;
            _selected = _first = 0;
            _message = note;
            _messageUntil = note == null ? 0 : Game.GameTime + 4000;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("abrir menu de registro: " + title);
            IsOpen = true;
        }

        public void Update(Ped player)
        {
            if (!IsOpen) return;
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            if (_entries.Count > 0)
            {
                if (Pressed(GTA.Control.FrontendUp)) _selected = Math.Max(0, _selected - 1);
                if (Pressed(GTA.Control.FrontendDown)) _selected = Math.Min(_entries.Count - 1, _selected + 1);
                for (int row = 0; row < Rows && _first + row < _entries.Count; row++)
                {
                    float ry = Y + 89f + row * RowH;
                    if (Pointer.Hover(X + 18f, ry, 388f, RowH - 2f) || Pointer.Click(X + 18f, ry, 388f, RowH - 2f)) _selected = _first + row;
                }
                _selected += Pointer.Wheel;
                _selected = Math.Max(0, Math.Min(_selected, _entries.Count - 1));
                if (_selected < _first) _first = _selected;
                if (_selected >= _first + Rows) _first = _selected - Rows + 1;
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
            var items = rest.Where(e => !e.Weapon.HasValue).ToList();
            for (int i = 0; i < items.Count; i++)
            {
                double angle = i * 2.1;
                var spot = _spot + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * (0.8f + 0.2f * i);
                Spawn.Ground(spot, out var ground);
                // Temporal: lo que se deja caduca a los 10 minutos de juego.
                _world.Drop(items[i].Stack, ground == Vector3.Zero ? _spot : ground, true);
            }
            _onClose?.Invoke(rest.Where(e => e.Weapon.HasValue).ToList());
            if (items.Count > 0) UltimoRefugio.Ui.Notices.Info("Dejas lo demás en el suelo.");
        }

        private void Draw(Ped player)
        {
            UiKit.Panel(X, Y, W, H, _title.ToUpperInvariant(), $"{_entries.Count} objetos");
            DrawSelectedName();
            UiKit.Box(X + 14f, Y + 64f, 400f, 372f, "Contenido");
            if (_entries.Count == 0) UiKit.Text("Vacío", X + 30f, Y + 100f, 0.4f, UiTheme.Muted);
            for (int row = 0; row < Rows && _first + row < _entries.Count; row++)
                DrawRow(_entries[_first + row], X + 24f, Y + 92f + row * RowH, _first + row == _selected);
            DrawSide(player);
            if (Game.GameTime < _messageUntil) UiKit.Text(_message, X + 24f, Y + H - 72f, 0.32f, UiTheme.Accent);
            float x = X + 20f, y = Y + H - 34f;
            x += UiKit.Hint(InputGlyphs.Accept, "Coger", x, y);
            x += UiKit.Hint(InputGlyphs.Split, "Coger todo", x, y);
            UiKit.Hint(InputGlyphs.Cancel, "Cerrar", x, y);
        }

        private static void DrawRow(LootEntry entry, float x, float y, bool selected)
        {
            var color = RarityInfo.Color(entry.Rarity);
            if (selected) UiKit.Rect(x - 6f, y - 3f, 388f, RowH - 2f, Color.FromArgb(70, UiTheme.Accent));
            UiKit.Slot(x, y, 44f, selected, false, color, false);
            ItemGlyphs.Icon(entry.Icon, entry.Category, x + 5f, y + 5f, 34f, UiTheme.Text);
            UiKit.Text(entry.Name, x + 56f, y + 2f, 0.4f, UiTheme.Text);
            UiKit.Text(RarityInfo.Name(entry.Rarity) + "  ·  " + CategoryNames.Of(entry.Category), x + 56f, y + 24f, 0.3f, color);
            if (entry.Count > 1) UiKit.Text("x" + entry.Count, x + 370f, y + 10f, 0.4f, UiTheme.Text, Alignment.Right);
        }

        private void DrawSide(Ped player)
        {
            float x = X + 430f;
            UiKit.Box(x, Y + 64f, W - 444f, 372f, "Tu mochila");
            float fraction = _backpack.MaxWeight <= 0f ? 0f : _backpack.Weight / _backpack.MaxWeight;
            UiKit.Text($"{_backpack.Weight:0.#} / {_backpack.MaxWeight:0.#} kg", x + 12f, y: Y + 96f, scale: 0.36f, color: UiTheme.Text);
            UiKit.Bar(x + 12f, Y + 122f, W - 444f - 24f, 5f, fraction, fraction > 0.9f ? UiTheme.Bad : UiTheme.Accent);
            UiKit.Text($"{_backpack.Free(player)} huecos libres", x + 12f, Y + 138f, 0.32f, UiTheme.Muted);
            if (_entries.Count == 0) return;
            var entry = _entries[_selected];
            float row = Y + 190f;
            UiKit.Text("SELECCIONADO", x + 12f, row - 22f, 0.28f, UiTheme.Muted);
            if (entry.Weight > 0f) UiKit.Text($"Peso {entry.Weight:0.##} kg", x + 12f, row, 0.32f, UiTheme.Muted);
            UiKit.Text(entry.Detail, x + 12f, row + 24f, 0.32f, UiTheme.Muted);
        }

        private void DrawSelectedName()
        {
            if (_entries.Count == 0) return;
            var entry = _entries[_selected];
            SelectedName.Draw(X, Y - 84f, W, 78f, entry.Name, RarityInfo.Color(entry.Rarity), RarityInfo.Name(entry.Rarity),
                entry.Count > 1 ? "x" + entry.Count : null);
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
