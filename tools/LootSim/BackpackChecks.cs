using System.Collections.Generic;
using UltimoRefugio.Bag;
using UltimoRefugio.Items;

namespace LootSim
{
    /// <summary>Cambiar de mochila: a una menor solo si cabe todo, y nunca mirando un hueco que ya no existe.</summary>
    internal static class BackpackChecks
    {
        public static void Run(List<string> failures)
        {
            void Check(bool ok, string what)
            {
                if (!ok) failures.Add("mochila: " + what);
            }

            var bag = new SlotInventory(30, 100f);
            var small = ItemCatalog.Get("bag_small");
            var large = ItemCatalog.Get("bag_large");
            bag.TryAdd(new ItemStack(small));
            bag.Move(0, 29);
            Check(BackpackSwap.Fits(bag, 29, large, 16, 40f), "no deja cambiar a una menor con sitio de sobra");
            Check(!BackpackSwap.Fits(bag, 29, large, 0, 40f), "deja cambiar sin hueco para la que se quita");
            Check(!BackpackSwap.Fits(bag, 29, large, 16, 1f), "deja cambiar pasando del peso");
            Check(!BackpackSwap.Fits(bag, 3, large, 16, 40f), "acepta un hueco vacío");
        }
    }
}
