using UltimoRefugio.Items;
using UltimoRefugio.Weapons;

namespace UltimoRefugio.Bag
{
    /// <summary>Qué PNG representa a cada objeto.</summary>
    internal static class ItemIcons
    {
        public static string Of(ItemDef def)
        {
            if (def.IsWeapon) return WeaponNames.IconOf(def.Weapon);
            // Las notas comparten dibujo; la ropa sin el suyo usa el de la categoría.
            if (def.Id.StartsWith("note_")) return "note";
            bool generic = def.Category == ItemCategory.Clothing && def.Id != "cloth_jacket" && def.Id != "cloth_vest";
            return generic ? "cat_Clothing" : def.Id;
        }
    }
}
