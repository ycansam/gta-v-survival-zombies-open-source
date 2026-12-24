using System;
using System.Drawing;
using GTA;
using GTA.UI;
using GTA.Native;
using UltimoRefugio.Bag;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Vehicles
{
    /// <summary>
    /// Maletero o interior de un coche a la izquierda y la mochila a la derecha, en dos rejillas.
    /// Cruceta o flechas: moverse · Aceptar: pasar el montón · X: pasar uno · Y: coger todo del coche · LB: ordenar · B: cerrar.
    /// </summary>
    internal sealed class StorageMenu
    {
        private const float PanelX = 70f, PanelY = 60f, PanelW = 1140f, PanelH = 600f;
        private const float LeftX = 90f, RightX = 670f, BoxY = 130f, BoxW = 520f, BoxH = 400f;
        private const float GridY = 162f, CellW = ItemCell.W, CellH = ItemCell.H, Gap = 6f, StripY = 548f;
        private const int Columns = 4, VisibleRows = 3;

        private readonly Inventory _inventory;
        private readonly Func<ItemStack, bool> _special;
        private readonly Func<ItemStack, bool> _canTakeAll;
        private readonly int[] _selected = new int[2];
        private readonly int[] _firstRow = new int[2];
        private SlotInventory _box;
        private IStorageSource _source;
        private Action _onChanged;
        private string _title;
        private int _side, _messageUntil;
        private bool _changed;
        private string _message;

        /// <param name="special">Objetos que no van a la rejilla (prendas): devuelve verdadero si los ha cogido.</param>
        public StorageMenu(Inventory inventory, Func<ItemStack, bool> special, Func<ItemStack, bool> canTakeAll)
        {
            _inventory = inventory;
            _special = special;
            _canTakeAll = canTakeAll;
        }

        public bool IsOpen { get; private set; }

        /// <param name="onChanged">Se llama al cerrar si el contenido ha cambiado, para que se guarde.</param>
        public void Open(IStorageSource source, SlotInventory box, Action onChanged)
        {
            _source = source;
            _box = box;
            _onChanged = onChanged;
            _title = source.SideTitle;
            _side = 0;
            _selected[0] = _selected[1] = 0;
            _firstRow[0] = _firstRow[1] = 0;
            _changed = false;
            _message = null;
            _messageUntil = 0;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("abrir contenedor " + _title);
            source.Opened();
            IsOpen = true;
        }

        public void Update(Ped player)
        {
            if (!IsOpen) return;
            if (_source == null || !_source.Valid(player)) { Close(); return; }
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            var pack = _inventory.Slots;
            Navigate(pack);
            Draw(pack);
            if (Pressed(GTA.Control.FrontendCancel)) { Close(); return; }
            var from = _side == 0 ? _box : pack;
            var to = _side == 0 ? pack : _box;
            int index = _selected[_side];
            if (Pressed(GTA.Control.FrontendAccept)) Move(from, to, index, int.MaxValue);
            else if (Pressed(GTA.Control.FrontendX)) Move(from, to, index, 1);
            else if (Pressed(GTA.Control.FrontendY)) TakeAll(pack);
            else if (Pressed(GTA.Control.FrontendLb)) { from.Sort(); _changed = true; }
        }

        public void Close()
        {
            IsOpen = false;
            _source?.Closed();
            if (_changed) _onChanged?.Invoke();
            _source = null;
            _box = null;
        }

        private SlotInventory Side(int side, SlotInventory pack) => side == 0 ? _box : pack;

        private void Navigate(SlotInventory pack)
        {
            var inv = Side(_side, pack);
            int sel = Math.Max(0, Math.Min(_selected[_side], inv.Size - 1));
            if (Pressed(GTA.Control.FrontendUp) && sel >= Columns) sel -= Columns;
            if (Pressed(GTA.Control.FrontendDown) && sel + Columns < inv.Size) sel += Columns;
            if (Pressed(GTA.Control.FrontendLeft))
            {
                if (sel % Columns == 0) { Jump(pack, sel / Columns, Columns - 1); inv = Side(_side, pack); sel = _selected[_side]; }
                else sel--;
            }
            else if (Pressed(GTA.Control.FrontendRight))
            {
                if (sel % Columns == Columns - 1 || sel == inv.Size - 1) { Jump(pack, sel / Columns, 0); inv = Side(_side, pack); sel = _selected[_side]; }
                else sel++;
            }
            _selected[_side] = sel;
            int row = sel / Columns;
            if (row < _firstRow[_side]) _firstRow[_side] = row;
            if (row >= _firstRow[_side] + VisibleRows) _firstRow[_side] = row - VisibleRows + 1;
        }

        // Pasa a la otra rejilla en la misma fila (o la última que tenga).
        private void Jump(SlotInventory pack, int row, int column)
        {
            int target = 1 - _side;
            var other = Side(target, pack);
            _selected[target] = Math.Max(0, Math.Min(other.Size - 1, row * Columns + column));
            int shown = _selected[target] / Columns;
            if (shown < _firstRow[target] || shown >= _firstRow[target] + VisibleRows) _firstRow[target] = Math.Max(0, shown - VisibleRows + 1);
            _side = target;
        }

        private void Move(SlotInventory from, SlotInventory to, int index, int count)
        {
            var stack = from[index];
            if (stack == null) return;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("coche: mover " + stack.Def.Id);
            // Las prendas del coche van al ropero, no a la mochila.
            if (from == _box && _special(stack))
            {
                from.Take(index, stack.Count);
                _changed = true;
                return;
            }
            int moved = StackTransfer.Move(from, to, index, count);
            if (moved > 0) _changed = true;
            else Say(to == _box ? "No cabe aquí." : "No te cabe: tira algo o usa una mochila mayor.");
        }

        private void TakeAll(SlotInventory pack)
        {
            int moved = 0;
            for (int i = 0; i < _box.Size; i++)
            {
                var stack = _box[i];
                if (stack == null || !_canTakeAll(stack)) continue;
                if (_special(stack)) { _box.Take(i, stack.Count); moved++; continue; }
                moved += StackTransfer.Move(_box, pack, i, int.MaxValue);
            }
            if (moved > 0) _changed = true;
            else Say("No te cabe nada más.");
        }

        private void Draw(SlotInventory pack)
        {
            UiKit.Panel(PanelX, PanelY, PanelW, PanelH, _title.ToUpperInvariant(), $"{Used(_box)} / {_box.Size} huecos");
            DrawSide(0, _title, _box, LeftX);
            DrawSide(1, "Tu mochila", pack, RightX);
            var shown = Side(_side, pack)[_selected[_side]];
            DrawStrip(shown);
            if (Game.GameTime < _messageUntil) UiKit.Text(_message, LeftX, StripY - 30f, 0.32f, UiTheme.Accent);
            float x = PanelX + 20f, y = PanelY + PanelH - 34f;
            x += UiKit.Hint(InputGlyphs.Accept, "Pasar montón", x, y);
            x += UiKit.Hint(InputGlyphs.Drop, "Pasar uno", x, y);
            x += UiKit.Hint(InputGlyphs.Split, "Coger todo", x, y);
            x += UiKit.Hint(InputGlyphs.Move, "Ordenar", x, y);
            UiKit.Hint(InputGlyphs.Cancel, "Cerrar", x, y);
        }

        private void DrawSide(int side, string title, SlotInventory inv, float boxX)
        {
            UiKit.Box(boxX, BoxY, BoxW, BoxH, title);
            float gx = boxX + 32f;
            int first = _firstRow[side] * Columns;
            for (int i = first; i < inv.Size && i < first + VisibleRows * Columns; i++)
            {
                int local = i - first;
                float cx = gx + local % Columns * (CellW + Gap), cy = GridY + local / Columns * (CellH + Gap);
                if (Pointer.Hover(cx, cy, CellW, CellH) || Pointer.Click(cx, cy, CellW, CellH)) { _side = side; _selected[side] = i; }
                DrawCell(inv[i], cx, cy, side == _side && i == _selected[side]);
            }
            float fraction = inv.MaxWeight <= 0f ? 0f : inv.Weight / inv.MaxWeight;
            int rows = (inv.Size + Columns - 1) / Columns;
            if (rows > VisibleRows)
                UiKit.Text($"Filas {_firstRow[side] + 1}-{_firstRow[side] + VisibleRows} de {rows}", boxX + BoxW - 10f, BoxY + 8f, 0.3f, UiTheme.Muted, Alignment.Right);
            UiKit.Text($"Peso {inv.Weight:0.#} / {inv.MaxWeight:0.#} kg", gx + 450f, BoxY + 340f, 0.36f, fraction > 0.9f ? UiTheme.Bad : UiTheme.Text, Alignment.Right);
            UiKit.Bar(gx, BoxY + 368f, 450f, 5f, fraction, fraction > 0.9f ? UiTheme.Bad : UiTheme.Accent);
        }

        private static void DrawCell(ItemStack stack, float x, float y, bool selected)
        {
            if (stack == null) { ItemCell.Draw(x, y, selected, false, true); return; }
            ItemCell.Draw(x, y, selected, false, false, LootEntry.Of(stack).Name, ItemIcons.Of(stack.Def), stack.Def.Category, stack.Def.Rarity,
                stack.Count, stack.Condition >= 75 ? null : ItemCondition.Name(stack));
        }

        private static void DrawStrip(ItemStack stack)
        {
            if (stack == null) { SelectedName.Draw(LeftX, StripY - 4f, 1100f, 76f, "Hueco vacío"); return; }
            SelectedName.Draw(LeftX, StripY - 4f, 1100f, 76f, LootEntry.Of(stack).Name, RarityInfo.Color(stack.Def.Rarity),
                RarityInfo.Name(stack.Def.Rarity), (ItemCondition.Name(stack) is string state ? state + "  ·  " : "")
                    + (stack.Def.Category == ItemCategory.Clothing ? LootEntry.Of(stack).Detail + "  ·  " : "")
                    + $"x{stack.Count}  ·  Peso {stack.TotalWeight:0.##} kg  ·  Valor {ItemCondition.Value(stack) * stack.Count}");
        }

        private static int Used(SlotInventory inv)
        {
            int used = 0;
            for (int i = 0; i < inv.Size; i++) if (inv[i] != null) used++;
            return used;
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
