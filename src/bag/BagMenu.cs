using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Items;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Bag
{
    /// <summary>
    /// El inventario en pantalla: a la izquierda el maniquí con la ropa y las armas puestas, en el centro la rejilla de
    /// huecos con peso y a la derecha la ficha del objeto elegido.
    /// Cruceta o flechas: moverse (izquierda desde la rejilla pasa al equipo) · Aceptar: opciones · X: tirar uno · Y: dividir ·
    /// LB: mover o fundir · RB: filtrar · RT: ordenar.
    /// </summary>
    internal sealed class BagMenu
    {
        private const float PanelX = 70f, PanelY = 46f, PanelW = 1140f, PanelH = 630f;
        private const float EquipX = 86f, EquipW = 336f, BoxX = 430f, BoxW = 464f, GridX = 437f, GridY = 196f, Gap = 6f, InfoX = 902f, InfoW = 292f;
        private const float ContentY = 104f, ContentH = 516f, NameH = 112f;
        private const int Columns = 4, VisibleRows = 4;
        private const float CellW = ItemCell.W, CellH = ItemCell.H;

        private readonly Backpack _backpack;
        private readonly ItemActions _actions;
        private readonly ItemOptions _options;
        private readonly Unequip _unequip;
        private readonly DropdownMenu _dropdown = new DropdownMenu();
        private OptionTarget _target;
        private PointF _anchor;
        private float _anchorSize;
        private int _selected, _equip, _firstRow, _moveFrom = -1;
        private BagFilter _filter;
        private BagSort _sort;
        private BagContents _contents;
        private bool _inEquipment;
        private string _message;
        private int _messageUntil;

        public BagMenu(Backpack backpack, ItemActions actions, ItemOptions options, Unequip unequip)
        {
            _backpack = backpack;
            _actions = actions;
            _options = options;
            _unequip = unequip;
        }

        public bool IsOpen { get; private set; }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            _selected = 0;
            _firstRow = 0;
            _contents?.Invalidate();
            _equip = 0;
            _inEquipment = false;
            _moveFrom = -1;
            _dropdown.Close();
        }

        public void Update(Ped player)
        {
            if (!IsOpen) return;
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            if (_contents == null) _contents = new BagContents(_backpack.Items, BuildGrid, items => AmmoBookReader.Read(items, _backpack.Slots));
            _contents.Refresh(player, _filter, _sort);
            var cells = _contents.Cells;
            var equipment = _contents.Equipment;
            _selected = Math.Max(0, Math.Min(_selected, cells.Count - 1));
            _equip = Math.Max(0, Math.Min(_equip, equipment.Count - 1));
            if (!_dropdown.IsOpen && !InputFocus.Active) { if (_inEquipment) MoveEquipment(equipment); else MoveGrid(cells.Count); }
            UltimoRefugio.Diagnostics.Breadcrumb.Step("dibujar inventario");
            if (_selected / Columns < _firstRow) _firstRow = _selected / Columns;
            if (_selected / Columns >= _firstRow + VisibleRows) _firstRow = _selected / Columns - VisibleRows + 1;
            Draw(cells, equipment, player);
            if (_dropdown.IsOpen)
            {
                // Con el desplegable abierto no se mueve la rejilla y Atrás solo lo cierra a él.
                var chosen = _dropdown.Update();
                if (chosen != null) { Execute(chosen, player); _contents.Invalidate(); }
                return;
            }
            if (InputFocus.Active) return;
            if (Pressed(GTA.Control.FrontendCancel)) { Toggle(); return; }
            if (Pressed(GTA.Control.FrontendRb)) NextFilter();
            else if (Pressed(GTA.Control.FrontendRt)) NextSort();
            else if (_inEquipment) ActEquipment(equipment[_equip], player);
            else if (cells.Count > 0) ActGrid(cells[_selected]);
        }

        private void OpenDropdown(OptionTarget target, float x, float y, float size, Ped player)
        {
            _target = target;
            _anchor = new PointF(x, y);
            _anchorSize = size;
            var options = _options.For(target, player);
            if (options.Count == 0) { Say("No hay nada que hacer aquí."); return; }
            _dropdown.Open(target.Title, options, x, y, size);
        }

        private void Execute(DropdownOption option, Ped player)
        {
            if (!option.Enabled) { Say(option.Reason); return; }
            UltimoRefugio.Diagnostics.Breadcrumb.Step("mochila: " + option.Id);
            var item = _target.Equip != null ? _target.Equip.Item : _target.Item;
            if (option.Id == "swap")
            {
                var list = _unequip.Alternatives(_target.Equip, player)
                    .Select(a => new DropdownOption { Id = "wear:" + a.Index, Text = a.Label }).ToList();
                _dropdown.Open("Cambiar por", list, _anchor.X, _anchor.Y, _anchorSize);
                return;
            }
            _dropdown.Close();
            if (option.Id.StartsWith("wear:")) { _unequip.Swap(int.Parse(option.Id.Substring(5)), player); return; }
            switch (option.Id)
            {
                case "unequip": Say(_unequip.Remove(_target.Equip, player) ? "Prenda guardada en la mochila." : "No se puede quitar."); break;
                case "use": if (item is BagItem use) _actions.Use(use, player); break;
                case "holster": _actions.Holster(player); break;
                case "drop": if (item is BagItem one) _actions.Drop(one, player); break;
                case "dropall": if (item is BagItem all) _actions.DropAll(all, player); break;
                case "split": if (_target.GridSlot >= 0) Say(_backpack.Slots.Split(_target.GridSlot) ? "Montón dividido." : "No se puede dividir (o no hay hueco libre)."); break;
                case "move": if (_target.GridSlot >= 0) Relocate(_target.GridSlot); break;
                case "inspect": if (item is BagItem info) Say(Inspect(info, _contents.Ammo)); else Say(_target.Equip?.Worn ?? _target.Title); break;
            }
        }

        private static string Inspect(BagItem item, AmmoBook ammo)
        {
            string name = item.Name;
            string weight = item.UnitWeight > 0f ? $" · {item.UnitWeight * item.Count:0.##} kg" : "";
            return $"{name} · {RarityInfo.Name(item.Rarity)}{weight} · {AmmoCard.Summary(ammo, item) ?? item.Detail}";
        }

        // Fuera de la rejilla va lo que no ocupa hueco: accesorios montados y ropa guardada; después, un hueco por casilla.
        private List<BagCell> BuildGrid(List<BagItem> items)
        {
            var cells = items.Where(i => i.Kind == BagKind.Accessory || i.Kind == BagKind.Clothing).Select(i => new BagCell { Item = i }).ToList();
            var slots = _backpack.Slots;
            for (int i = 0; i < slots.Size; i++)
            {
                var item = items.FirstOrDefault(b => b.Kind == BagKind.Stack && b.Key == i);
                cells.Add(new BagCell { Slot = i, Item = slots[i] != null ? item : (BagItem?)null });
            }
            return cells;
        }

        private void ActGrid(BagCell current)
        {
            if (Pressed(GTA.Control.FrontendAccept) && current.Item is BagItem use)
            {
                float x = GridX + _selected % Columns * (CellW + Gap), y = GridY + (_selected / Columns - _firstRow) * (CellH + Gap);
                OpenDropdown(new OptionTarget { Item = use, GridSlot = current.Slot }, x, y, CellW, Game.Player.Character);
            }
            else if (Pressed(GTA.Control.FrontendX) && current.Item is BagItem drop) { _actions.Drop(drop, Game.Player.Character); _contents.Invalidate(); }
            else if (Pressed(GTA.Control.FrontendY) && current.Slot >= 0)
            {
                Say(_backpack.Slots.Split(current.Slot) ? "Montón dividido." : "No se puede dividir (o no hay hueco libre).");
                _contents.Invalidate();
            }
            else if (Pressed(GTA.Control.FrontendLb) && current.Slot >= 0) { Relocate(current.Slot); _contents.Invalidate(); }
        }

        private void NextFilter()
        {
            _filter = (BagFilter)(((int)_filter + 1) % 6);
            _selected = _firstRow = 0;
            _moveFrom = -1;
            _contents.Invalidate();
        }

        private void NextSort()
        {
            _sort = (BagSort)(((int)_sort + 1) % 4);
            _selected = _firstRow = 0;
            _moveFrom = -1;
            _contents.Invalidate();
        }

        private void ActEquipment(EquipSlot slot, Ped player)
        {
            if (Pressed(GTA.Control.FrontendAccept))
            {
                if (!slot.Filled) return;
                var at = EquipmentPanel.Where(slot, EquipX, ContentY + 24f, EquipW);
                OpenDropdown(new OptionTarget { Equip = slot, Item = slot.Item }, at.X, at.Y, EquipmentPanel.SlotSize, player);
            }
            else if (Pressed(GTA.Control.FrontendX) && slot.Item is BagItem drop) { _actions.Drop(drop, player); _contents.Invalidate(); }
        }

        private void Relocate(int slot)
        {
            // Mover huecos solo tiene sentido viéndolos en su orden.
            if (_filter != BagFilter.All || _sort != BagSort.Slots) { Say("Para mover, vuelve a «Todo» y orden «Huecos»."); return; }
            if (_moveFrom < 0)
            {
                if (_backpack.Slots[slot] == null) return;
                _moveFrom = slot;
                Say($"Elige el hueco de destino y pulsa {InputGlyphs.Move} otra vez.");
                return;
            }
            _backpack.Slots.Move(_moveFrom, slot);
            _moveFrom = -1;
        }

        private void MoveGrid(int count)
        {
            if (count == 0)
            {
                if (Pressed(GTA.Control.FrontendLeft)) { _inEquipment = true; _equip = 6; }
                return;
            }
            if (Pointer.Wheel != 0) _selected = Math.Max(0, Math.Min(count - 1, _selected + Pointer.Wheel * Columns));
            if (Pressed(GTA.Control.FrontendLeft))
            {
                if (_selected % Columns == 0) { _inEquipment = true; _equip = 6; }
                else _selected--;
            }
            if (Pressed(GTA.Control.FrontendRight)) _selected = Math.Min(count - 1, _selected + 1);
            if (Pressed(GTA.Control.FrontendUp)) _selected = Math.Max(0, _selected - Columns);
            if (Pressed(GTA.Control.FrontendDown)) _selected = Math.Min(count - 1, _selected + Columns);
        }

        private void MoveEquipment(List<EquipSlot> slots)
        {
            var at = slots[_equip];
            int Find(int col, int row) => slots.FindIndex(s => s.Col == col && s.Row == row);
            bool weapons = at.Row >= EquipmentReader.WeaponRow;
            if (Pressed(GTA.Control.FrontendUp))
            {
                int target = weapons ? Find(at.Col < 3 ? 0 : 1, 5) : Find(at.Col, at.Row - 1);
                if (target < 0 && weapons) target = Find(1, 4);
                if (target >= 0) _equip = target;
            }
            else if (Pressed(GTA.Control.FrontendDown))
            {
                if (weapons) return;
                int target = Find(at.Col, at.Row + 1);
                _equip = target >= 0 ? target : Find(at.Col == 0 ? 0 : 3, EquipmentReader.WeaponRow);
            }
            else if (Pressed(GTA.Control.FrontendLeft))
            {
                int target = weapons ? Find(at.Col - 1, at.Row) : at.Col == 1 ? Find(0, Math.Min(at.Row, 5)) : -1;
                if (target >= 0) _equip = target;
            }
            else if (Pressed(GTA.Control.FrontendRight))
            {
                if (weapons) { if (at.Col < 5) _equip = Find(at.Col + 1, at.Row); else _inEquipment = false; }
                else if (at.Col == 0) _equip = Math.Max(Find(1, Math.Min(at.Row, 4)), 0);
                else _inEquipment = false;
            }
        }

        private void Draw(List<BagCell> cells, List<EquipSlot> equipment, Ped player)
        {
            var slots = _backpack.Slots;
            int used = Enumerable.Range(0, slots.Size).Count(i => slots[i] != null);
            UiKit.Panel(PanelX, PanelY, PanelW, PanelH, "INVENTARIO", $"{used} / {_backpack.Capacity} huecos");
            UiKit.Box(EquipX, ContentY, EquipW, ContentH, "Equipo");
            PointAtEquipment(equipment);
            EquipmentPanel.Draw(equipment, EquipX, ContentY + 24f, EquipW, _equip, _inEquipment);

            UiKit.Box(BoxX, ContentY, BoxW, ContentH, "Mochila");
            DrawWeight();
            DrawChips();
            if (cells.Count == 0) UiKit.Text("Nada de este tipo.", GridX + 8f, GridY + 8f, 0.4f, UiTheme.Muted);
            // Lo elegido, para marcar en la rejilla lo que combina con ello.
            var chosen = _inEquipment ? equipment[_equip].Item : cells.Count == 0 ? null : cells[_selected].Item;
            for (int i = _firstRow * Columns; i < cells.Count && i < (_firstRow + VisibleRows) * Columns; i++)
            {
                float x = GridX + i % Columns * (CellW + Gap), y = GridY + (i / Columns - _firstRow) * (CellH + Gap);
                if (Pointer.Hover(x, y, CellW, CellH) || Pointer.Click(x, y, CellW, CellH)) { _selected = i; _inEquipment = false; }
                bool fits = chosen is BagItem a && cells[i].Item is BagItem b && _contents.Ammo.Matches(a, b);
                DrawCell(cells[i], x, y, !_inEquipment && i == _selected, cells[i].Slot >= 0 && cells[i].Slot == _moveFrom, fits);
            }
            int rows = (cells.Count + Columns - 1) / Columns;
            if (rows > VisibleRows)
                UiKit.Text($"Filas {_firstRow + 1}-{_firstRow + VisibleRows} de {rows}", BoxX + BoxW - 10f, ContentY + 8f, 0.3f, UiTheme.Muted, Alignment.Right);
            var current = _inEquipment || cells.Count == 0 ? null : cells[_selected];
            DrawInfo(_inEquipment ? equipment[_equip] : null, current?.Item, current, player);
            if (Game.GameTime < _messageUntil) UiKit.Text(_message, GridX, ContentY + ContentH - 24f, 0.34f, UiTheme.Accent);
            DrawHints();
        }

        private void DrawChips()
        {
            if (Chip(GridX, $"{InputGlyphs.Filter}  Ver: {BagList.Name(_filter)}")) NextFilter();
            if (Chip(GridX + 228f, $"{InputGlyphs.Sort}  Orden: {BagList.Name(_sort)}")) NextSort();
        }

        private static bool Chip(float x, string text)
        {
            const float y = 166f, w = 222f, h = 24f;
            UiKit.Rect(x, y, w, h, UiTheme.Slot);
            UiKit.Text(text, x + w / 2f, y + 3f, 0.3f, UiTheme.Text, Alignment.Center);
            return Pointer.Tap(x, y, w, h);
        }

        // El ratón sobre un hueco de equipo lo elige; el clic hace lo mismo que Aceptar.
        private void PointAtEquipment(List<EquipSlot> equipment)
        {
            for (int i = 0; i < equipment.Count; i++)
            {
                var at = EquipmentPanel.Where(equipment[i], EquipX, ContentY + 24f, EquipW);
                float s = EquipmentPanel.SlotSize;
                if (Pointer.Hover(at.X, at.Y, s, s) || Pointer.Click(at.X, at.Y, s, s)) { _equip = i; _inEquipment = true; }
            }
        }

        private void DrawWeight()
        {
            float fraction = _backpack.MaxWeight <= 0f ? 0f : _backpack.Weight / _backpack.MaxWeight;
            string full = fraction > 0.9f ? "  ¡CASI LLENA!" : "";
            UiKit.Text($"Peso {_backpack.Weight:0.#} / {_backpack.MaxWeight:0.#} kg{full}", GridX, 134f, 0.36f, fraction > 0.9f ? UiTheme.Bad : UiTheme.Text);
            UiKit.Bar(GridX, 156f, BoxW - 14f, 5f, fraction, fraction > 0.9f ? UiTheme.Bad : UiTheme.Accent);
        }

        private static void DrawCell(BagCell cell, float x, float y, bool selected, bool lifted, bool fits)
        {
            if (!(cell.Item is BagItem item)) { ItemCell.Draw(x, y, selected, lifted, true); return; }
            ItemCell.Draw(x, y, selected, lifted, false, item.Name, item.Icon, item.Category, item.Rarity, item.Count, item.State, fits ? "SIRVE" : null);
        }

        private void DrawInfo(EquipSlot slot, BagItem? gridItem, BagCell cell, Ped player)
        {
            UiKit.Box(InfoX, ContentY, InfoW, ContentH, null);
            float x = InfoX + 16f, y = ContentY + 128f;
            var item = slot != null ? slot.Item : gridItem;
            if (!(item is BagItem it))
            {
                string title = slot != null ? slot.Worn ?? slot.Label : cell != null && cell.Slot >= 0 ? "Hueco vacío" : "";
                string note = slot == null ? null : slot.Worn != null ? slot.Label : "Nada equipado";
                SelectedName.Draw(InfoX, ContentY, InfoW, NameH, title, extra: note);
                if (slot != null && slot.Worn != null && slot.IsGarment) UiKit.Text($"Protección +{slot.Protection}%", x, y, 0.34f, UiTheme.Text);
                return;
            }
            var color = RarityInfo.Color(it.Rarity);
            string name = it.Name;
            SelectedName.Draw(InfoX, ContentY, InfoW, NameH, name, color, RarityInfo.Name(it.Rarity), it.Count > 1 ? "x" + it.Count : null);
            UiKit.Slot(x, y, 84f, false, false, color, false);
            ItemGlyphs.Icon(it.Icon, it.Category, x + 8f, y + 8f, 68f, UiTheme.Text);
            UiKit.Text(it.Kind == BagKind.Weapon || it.Kind == BagKind.Pack || it.Kind == BagKind.Accessory ? "En uso" : "En la mochila",
                x + 98f, y + 30f, 0.34f, UiTheme.Muted);
            float row = y + 106f;
            Line("Categoría", CategoryNames.Of(it.Category), x, ref row);
            if (it.State != null) Line("Estado", it.State, x, ref row);
            if (slot?.Caption != null) Line("Ranura", slot.Label, x, ref row);
            var ammo = AmmoCard.For(_contents.Ammo, it, AmmoPanel.Chars);
            // Un arma es siempre una: la cantidad se omite para dejar sitio a su munición.
            if (it.Count > 0 && _contents.Ammo.Gun(it) == null) Line("Cantidad", it.Count.ToString(), x, ref row);
            if (it.UnitWeight > 0f) Line("Peso", $"{it.UnitWeight * it.Count:0.##} kg", x, ref row);
            bool packed = !string.IsNullOrEmpty(it.Detail);
            if (it.Kind == BagKind.Weapon)
                Line("Accesorios", UltimoRefugio.Weapons.Attachments.Worn(player, unchecked((uint)it.Key)).Count.ToString(), x, ref row);
            // El detalle puede ser largo: va en sus propias líneas. En las armas lo sustituye el bloque de munición.
            if (packed && (ammo == null || _contents.Ammo.Gun(it) == null)) { Paragraph(it.Detail, x, row + 4f); row += 30f; }
            if (ammo != null) AmmoPanel.Draw(ammo, x, row + 4f, InfoW - 32f, ContentY + ContentH - 4f);
        }

        private static void Line(string label, string value, float x, ref float y)
        {
            UiKit.Rect(x, y - 4f, InfoW - 32f, 1f, UiTheme.Line);
            UiKit.Text(label, x, y, 0.32f, UiTheme.Muted);
            UiKit.Text(value, x + InfoW - 32f, y, 0.32f, UiTheme.Text, Alignment.Right);
            y += 28f;
        }

        private static void Paragraph(string text, float x, float y)
        {
            string line = "";
            foreach (var word in text.Split(' '))
            {
                if (line.Length + word.Length > 36) { UiKit.Text(line, x, y, 0.3f, UiTheme.Muted); y += 19f; line = ""; }
                line += (line.Length == 0 ? "" : " ") + word;
            }
            UiKit.Text(line, x, y, 0.3f, UiTheme.Muted);
        }

        private void DrawHints()
        {
            float x = PanelX + 20f, y = PanelY + PanelH - 34f;
            x += UiKit.Hint(InputGlyphs.Accept, "Opciones", x, y);
            x += UiKit.Hint(InputGlyphs.Drop, "Tirar uno", x, y);
            x += UiKit.Hint(InputGlyphs.Split, "Dividir", x, y);
            x += UiKit.Hint(InputGlyphs.Move, "Mover / fundir", x, y);
            x += UiKit.Hint(InputGlyphs.Navigate, "Moverse / equipo", x, y, InputGlyphs.Pad ? "dpad" : null);
            UiKit.Hint(InputGlyphs.Cancel, "Cerrar", x, y);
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
