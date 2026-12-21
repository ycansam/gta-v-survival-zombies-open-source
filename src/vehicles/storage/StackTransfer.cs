using UltimoRefugio.Items;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Pasa objetos de un contenedor a otro: el montón entero si cabe; si no, unidad a unidad mientras quepa.</summary>
    internal static class StackTransfer
    {
        /// <summary>Devuelve cuántas unidades se han movido; lo que no cabe se queda donde estaba.</summary>
        public static int Move(SlotInventory from, SlotInventory to, int index, int count)
        {
            var taken = from.Take(index, count);
            if (taken == null) return 0;
            if (to.TryAdd(taken)) return taken.Count;
            int moved = 0;
            while (moved < taken.Count && to.TryAdd(Copy(taken, 1))) moved++;
            int left = taken.Count - moved;
            if (left > 0) GiveBack(from, Copy(taken, left));
            return moved;
        }

        private static ItemStack Copy(ItemStack source, int count) =>
            new ItemStack(source.Def, count) { Charge = source.Charge, Attachments = source.Attachments };

        // Lo devuelto cabía antes de sacarlo: se vuelve a poner sin mirar el peso máximo.
        private static void GiveBack(SlotInventory box, ItemStack stack)
        {
            float saved = box.MaxWeight;
            box.MaxWeight = float.MaxValue;
            box.TryAdd(stack);
            box.MaxWeight = saved;
        }
    }
}
