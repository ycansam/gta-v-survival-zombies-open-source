using UltimoRefugio.Items;

namespace UltimoRefugio.Bag
{
    /// <summary>Si cabe todo al cambiar la mochila puesta por la del hueco, sin motor de juego.</summary>
    internal static class BackpackSwap
    {
        /// <param name="previous">La que se lleva y volverá a la rejilla; nula si no lleva ninguna.</param>
        /// <param name="size">Huecos y <paramref name="maxWeight"/> que habrá con la nueva.</param>
        public static bool Fits(SlotInventory bag, int slot, ItemDef previous, int size, float maxWeight)
        {
            var next = bag[slot];
            if (next == null) return false;
            int used = previous == null ? 0 : 1;
            for (int i = 0; i < bag.Size; i++) if (bag[i] != null) used++;
            if (next.Count == 1) used--;
            float weight = bag.Weight - next.Def.Weight + (previous?.Weight ?? 0f);
            return used <= size && weight <= maxWeight + 1e-4f;
        }
    }
}
