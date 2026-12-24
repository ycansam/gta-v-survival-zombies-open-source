using GTA;
using UltimoRefugio.Items;
using UltimoRefugio.Weapons;

namespace UltimoRefugio.Bag
{
    /// <summary>Una cosa dentro de un contenedor registrable: un montón de objetos o un arma con su munición.</summary>
    internal sealed class LootEntry
    {
        public ItemStack Stack;
        public WeaponHash? Weapon;
        public int Ammo;

        public static LootEntry Of(ItemStack stack) => new LootEntry { Stack = stack };

        public static LootEntry Gun(WeaponHash weapon, int ammo) => new LootEntry { Weapon = weapon, Ammo = ammo };

        public string Name => Weapon.HasValue ? WeaponTitle(Weapon.Value)
            : Stack.Def.Id == "garment" ? Clothing.GarmentNames.OfStack(Stack.Attachments) : Stack.Def.Name;

        public Rarity Rarity => Weapon.HasValue ? WeaponNames.RarityOf((uint)Weapon.Value) : Stack.Def.Rarity;

        public ItemCategory Category => Weapon.HasValue ? ItemCategory.Weapon
            : Stack.Def.Id == "garment" ? ItemCategory.Clothing : Stack.Def.Category;

        public string Icon => Weapon.HasValue ? WeaponNames.IconOf((uint)Weapon.Value)
            : ItemIcons.Of(Stack.Def);

        public int Count => Weapon.HasValue ? 1 : Stack.Count;

        public float Weight => Weapon.HasValue ? 0f : Stack.TotalWeight;

        public string Detail => Weapon.HasValue ? $"{Ammo} balas"
            : Stack.Def.Id == "garment" ? $"Protección +{ProtectionOf(Stack)}%"
            // La prenda concreta se elige al cogerla: la protección del objeto es orientativa.
            : Stack.Def.Category == ItemCategory.Clothing ? $"Protección aprox. +{Clothing.ProtectionTable.OfItem(Stack.Def.Id)}%"
            : ItemCondition.Detail(Stack);

        private static int ProtectionOf(ItemStack stack)
        {
            var g = Garment.Parse((stack.Attachments ?? "").Replace('_', ':'));
            return g == null ? 0 : Clothing.ClothingProtection.Of(g);
        }

        private static string WeaponTitle(WeaponHash weapon)
        {
            var label = GTA.Weapon.GetDisplayNameFromHash(weapon);
            var name = string.IsNullOrEmpty(label) ? null : Game.GetLocalizedString(label);
            return string.IsNullOrEmpty(name) ? weapon.ToString() : name;
        }
    }
}
