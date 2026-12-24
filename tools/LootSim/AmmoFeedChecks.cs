using System.Collections.Generic;
using UltimoRefugio.Bag;
using UltimoRefugio.Items;

namespace LootSim
{
    /// <summary>El arma vacía se carga con lo de la mochila, sin crear ni perder balas.</summary>
    internal static class AmmoFeedChecks
    {
        public static void Run(List<string> failures)
        {
            void Check(bool ok, string what)
            {
                if (!ok) failures.Add("recarga: " + what);
            }

            var family = AmmoTable.OfItem("ammo_pistol");
            var bag = new SlotInventory(16, 100f);
            bag.TryAdd(new ItemStack(ItemCatalog.Get("ammo_pistol"), 10));
            Check(AmmoFeed.Take(bag, family, 12, 12) == 0, "carga con el cargador lleno");
            Check(AmmoFeed.Take(bag, family, 0, 12) == 24 && bag.Count("ammo_pistol") == 4, "no llena dos cargadores");
            Check(AmmoFeed.Take(bag, family, 0, 12) == 16 && bag.Count("ammo_pistol") == 0, "no entrega lo que queda");
            Check(AmmoFeed.Take(bag, family, 0, 12) == 0, "crea balas de la nada");
        }
    }
}
