using UltimoRefugio.Items;
using UltimoRefugio.Weapons;

namespace UltimoRefugio.Bag
{
    /// <summary>Qué PNG representa a cada objeto.</summary>
    internal static class ItemIcons
    {
        private static readonly string[] Plain = { "jewels", "watch", "figurine", "photo", "briefcase", "car_key", "safe_key", "map_stash", "key_site", "mag_pistol", "mag_smg", "mag_rifle" };

        public static string Of(ItemDef def)
        {
            if (def.IsWeapon) return WeaponNames.IconOf(def.Weapon);
            bool generic = def.Category == ItemCategory.Clothing && def.Id != "cloth_jacket" && def.Id != "cloth_vest";
            // Los objetos sin dibujo propio usan el de su categoría.
            if (def.Id.StartsWith("note_") || def.Id.StartsWith("unique_") || def.Id.StartsWith("gun_")
                || System.Array.IndexOf(Plain, def.Id) >= 0) return "cat_" + def.Category;
            return generic ? "cat_Clothing" : def.Id;
        }
    }
}
