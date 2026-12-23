using System;
using System.Globalization;

namespace UltimoRefugio.Items
{
    /// <summary>Guardado y recogida de lo tirado en el suelo, sin motor de juego.</summary>
    internal static class GroundRules
    {
        public static string Write(ItemStack stack, float x, float y, float z) =>
            ItemSerializer.Write(stack) + ":" + string.Format(CultureInfo.InvariantCulture, "{0};{1};{2}", x, y, z);

        public static bool Read(string entry, out ItemStack stack, out float x, out float y, out float z)
        {
            stack = null;
            x = y = z = 0f;
            int cut = entry.LastIndexOf(':');
            if (cut < 0) return false;
            stack = ItemSerializer.Read(entry.Substring(0, cut));
            var at = entry.Substring(cut + 1).Split(';');
            return stack != null && at.Length == 3
                && float.TryParse(at[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                && float.TryParse(at[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y)
                && float.TryParse(at[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z);
        }

        /// <summary>Verdadero si el montón entero ha pasado al jugador y hay que quitarlo del suelo.</summary>
        public static bool Take(ItemStack stack, Func<ItemStack, bool> special, SlotInventory bag) =>
            special(stack) || bag.TryAdd(stack);
    }
}
