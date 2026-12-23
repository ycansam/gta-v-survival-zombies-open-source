using System.Collections.Generic;
using System.Drawing;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Bag
{
    /// <summary>Dibuja el maniquí con sus huecos de ropa a los lados y la fila de armas debajo.</summary>
    internal static class EquipmentPanel
    {
        public const float SlotSize = 54f, Gap = 9f;

        public static void Draw(List<EquipSlot> slots, float x, float y, float width, int selected, bool active)
        {
            float figureX = x + width / 2f - 75f, figureY = y + 6f;
            // Líneas tenues de cada hueco hacia el cuerpo, bajo la silueta.
            foreach (var slot in slots)
            {
                if (slot.Row >= EquipmentReader.WeaponRow) continue;
                var at = Where(slot, x, y, width);
                float from = slot.Col == 0 ? at.X + SlotSize : x + width / 2f;
                float to = slot.Col == 0 ? x + width / 2f : at.X;
                UiKit.Rect(from, at.Y + SlotSize / 2f, to - from, 1f, Color.FromArgb(45, 255, 255, 255));
            }
            UiKit.Sprite("mannequin", figureX, figureY, 150f, 323f, Color.FromArgb(160, 130, 140, 158));
            int total = Clothing.ClothingProtection.Total(slots);
            UiKit.Text($"Protección total {total}%", x + width / 2f, y + 6f + 330f, 0.34f, total > 0 ? UiTheme.Good : UiTheme.Muted, GTA.UI.Alignment.Center);
            for (int i = 0; i < slots.Count; i++) DrawSlot(slots[i], Where(slots[i], x, y, width), active && i == selected);
        }

        public static PointF Where(EquipSlot slot, float x, float y, float width)
        {
            if (slot.Row >= EquipmentReader.WeaponRow)
            {
                float step = (width - 8f - SlotSize) / 5f;
                return new PointF(x + 4f + slot.Col * step, y + 6f + 6f * (SlotSize + Gap) + 14f);
            }
            float left = slot.Col == 0 ? x + 10f : x + width - 10f - SlotSize;
            return new PointF(left, y + 6f + slot.Row * (SlotSize + Gap));
        }

        private static void DrawSlot(EquipSlot slot, PointF at, bool selected)
        {
            Color? ring = slot.Item is BagItem item ? UltimoRefugio.Items.RarityInfo.Color(item.Rarity)
                : slot.Worn != null ? Color.FromArgb(150, UiTheme.Good) : (Color?)null;
            UiKit.Slot(at.X, at.Y, SlotSize, selected, false, ring, !slot.Filled);
            if (slot.Caption != null)
                UiKit.Text(slot.Caption, at.X + SlotSize / 2f, at.Y + SlotSize + 1f, 0.22f, selected ? UiTheme.Accent : UiTheme.Muted, GTA.UI.Alignment.Center);
            if (slot.Item is BagItem held)
                ItemGlyphs.Icon(held.Icon, held.Category, at.X + 6f, at.Y + 6f, SlotSize - 12f, UiTheme.Text);
            else
                UiKit.Sprite(slot.Icon, at.X + 9f, at.Y + 9f, SlotSize - 18f, SlotSize - 18f,
                    slot.Worn != null ? UiTheme.Text : Color.FromArgb(70, UiTheme.Muted));
        }
    }
}
