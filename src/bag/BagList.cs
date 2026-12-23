using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Items;

namespace UltimoRefugio.Bag
{
    /// <summary>Una casilla de la mochila: lo que hay y, si es un hueco de la rejilla, cuál.</summary>
    internal sealed class BagCell
    {
        public BagItem? Item;
        public int Slot = -1;
    }

    internal enum BagFilter { All, Weapons, Consumables, Gear, Materials, Special }

    internal enum BagSort { Slots, Name, Weight, Category }

    /// <summary>Qué casillas se ven y en qué orden. Solo cambia la vista: los huecos guardados no se mueven.</summary>
    internal static class BagList
    {
        public static List<BagCell> View(IEnumerable<BagCell> cells, BagFilter filter, BagSort sort)
        {
            if (filter == BagFilter.All && sort == BagSort.Slots) return cells.ToList();
            var shown = cells.Where(c => c.Item.HasValue && (filter == BagFilter.All || GroupOf(c.Item.Value.Category) == filter));
            switch (sort)
            {
                case BagSort.Name: return shown.OrderBy(c => c.Item.Value.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
                case BagSort.Weight: return shown.OrderByDescending(c => c.Item.Value.UnitWeight * c.Item.Value.Count).ToList();
                case BagSort.Category:
                    return shown.OrderBy(c => c.Item.Value.Category).ThenBy(c => c.Item.Value.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
                default: return shown.ToList();
            }
        }

        public static BagFilter GroupOf(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Weapon:
                case ItemCategory.Ammo:
                case ItemCategory.Attachment: return BagFilter.Weapons;
                case ItemCategory.Food:
                case ItemCategory.Drink:
                case ItemCategory.Medicine: return BagFilter.Consumables;
                case ItemCategory.Clothing:
                case ItemCategory.Backpack:
                case ItemCategory.Gear:
                case ItemCategory.Tool: return BagFilter.Gear;
                case ItemCategory.Special: return BagFilter.Special;
                default: return BagFilter.Materials;
            }
        }

        public static string Name(BagFilter filter)
        {
            switch (filter)
            {
                case BagFilter.Weapons: return "Armas";
                case BagFilter.Consumables: return "Consumibles";
                case BagFilter.Gear: return "Equipo";
                case BagFilter.Materials: return "Materiales";
                case BagFilter.Special: return "Especiales";
                default: return "Todo";
            }
        }

        public static string Name(BagSort sort)
        {
            switch (sort)
            {
                case BagSort.Name: return "Nombre";
                case BagSort.Weight: return "Peso";
                case BagSort.Category: return "Categoría";
                default: return "Huecos";
            }
        }
    }
}
