using System;

namespace UltimoRefugio.Items
{
    /// <summary>Guardado y recogida de lo tirado en el suelo, sin motor de juego.</summary>
    internal static class GroundRules
    {
        public static string Write(ItemStack stack, float x, float y, float z, double left = double.PositiveInfinity) =>
            ItemSerializer.Write(stack) + ":" + GroundSpot.Write(x, y, z, left);

        public static bool Read(string entry, out ItemStack stack, out float x, out float y, out float z) =>
            Read(entry, out stack, out x, out y, out z, out _);

        public static bool Read(string entry, out ItemStack stack, out float x, out float y, out float z, out double left)
        {
            stack = null;
            x = y = z = 0f;
            left = double.PositiveInfinity;
            int cut = entry.LastIndexOf(':');
            if (cut < 0) return false;
            stack = ItemSerializer.Read(entry.Substring(0, cut));
            return stack != null && GroundSpot.Read(entry.Substring(cut + 1), out x, out y, out z, out left);
        }

        /// <summary>Verdadero si el montón entero ha pasado al jugador y hay que quitarlo del suelo.</summary>
        public static bool Take(ItemStack stack, Func<ItemStack, bool> special, SlotInventory bag) =>
            special(stack) || bag.TryAdd(stack);
    }
}
