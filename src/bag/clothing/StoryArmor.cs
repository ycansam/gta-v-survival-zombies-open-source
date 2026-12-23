using System.Collections.Generic;

namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>Recuerda qué prendas de un personaje de la historia protegen (sus índices no tienen nombre de catálogo).</summary>
    internal static class StoryArmor
    {
        private static readonly Dictionary<(int, bool, int, int, int), int> Known = new Dictionary<(int, bool, int, int, int), int>();

        public static void Remember(Garment g)
        {
            if (g.Bonus > 0) Known[(g.Model, g.Prop, g.Slot, g.Drawable, g.Texture)] = g.Bonus;
        }

        public static int Of(int model, bool prop, int slot, int drawable, int texture) =>
            Known.TryGetValue((model, prop, slot, drawable, texture), out var percent) ? percent : 0;
    }
}
