using System;

namespace UltimoRefugio.Items
{
    /// <summary>Cambios en la rejilla de todo o nada: si algo no cabe o falla, queda como estaba.</summary>
    internal static class Exchange
    {
        public static bool Atomic(SlotInventory inventory, Func<bool> operation)
        {
            var before = inventory.Snapshot();
            if (operation()) return true;
            inventory.Restore(before);
            return false;
        }
    }
}
