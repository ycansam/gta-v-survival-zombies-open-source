using GTA;
using UltimoRefugio.Items;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>La prenda que a veces aparece al registrar: es un objeto más del contenedor, no se coge sola.</summary>
    internal static class FoundClothing
    {
        /// <summary>Montón «garment» con la prenda concreta; nulo si no sale ninguna.</summary>
        public static ItemStack Roll(Ped player, int percent)
        {
            if (Spawn.Next(0, 100) >= percent) return null;
            var garment = Garment.Random(player);
            return garment == null ? null : AsStack(garment);
        }

        /// <summary>La prenda como objeto suelto: es lo que va en un contenedor o en la bolsa del suelo.</summary>
        public static ItemStack AsStack(Garment garment) =>
            new ItemStack(ItemCatalog.Get("garment")) { Attachments = garment.Serialize().Replace(':', '_') };
    }
}
