using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using UltimoRefugio.Resources;

namespace UltimoRefugio.Bag
{
    /// <summary>Huecos limitados sobre lo que ya se tiene: armas, existencias y ropa.</summary>
    internal sealed class Backpack
    {
        private static string StateOf(Garment g)
        {
            string key = Clothing.GarmentWear.Key(g.Model, g.Prop, g.Slot, g.Drawable, g.Texture);
            int c = Clothing.GarmentWear.Get(key);
            string blood = Clothing.GarmentWear.Bloody(key) ? ", ensangrentada" : "";
            return (c >= 75 ? "en buen estado" : c >= 45 ? "gastada" : "rota") + blood;
        }

        private readonly Inventory _inventory;
        private readonly Closet _closet;
        private readonly BackpackGear _gear;

        public Backpack(Inventory inventory, Closet closet, BackpackGear gear)
        {
            _gear = gear;
            _inventory = inventory;
            _closet = closet;
        }

        public int Capacity => _inventory.Slots.Size;

        public UltimoRefugio.Items.SlotInventory Slots => _inventory.Slots;
        public float Weight => _inventory.Slots.Weight;
        public float MaxWeight => _inventory.Slots.MaxWeight;

        // Las armas equipadas van en sus ranuras: no ocupan huecos de mochila.
        public int Free(Ped player) => Math.Max(0, Capacity - Items(player).Count(i => i.Kind != BagKind.Weapon));

        public List<BagItem> Items(Ped player)
        {
            var items = new List<BagItem>();
            foreach (WeaponHash weapon in UltimoRefugio.Weapons.WeaponNames.Known.Select(h => (WeaponHash)h))
            {
                if (weapon == WeaponHash.Unarmed || weapon == WeaponHash.Parachute
                    || !Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, player, (uint)weapon, false)) continue;
                int ammo = Function.Call<int>(Hash.GET_AMMO_IN_PED_WEAPON, player, (uint)weapon);
                items.Add(new BagItem { Kind = BagKind.Weapon, Key = unchecked((int)weapon),
                    Label = ammo > 1 ? $"{Name(weapon)}  ({ammo} balas)" : Name(weapon),
                    Category = UltimoRefugio.Items.ItemCategory.Weapon, Count = 1, Rounds = ammo, Icon = UltimoRefugio.Weapons.WeaponNames.IconOf((uint)weapon),
                    Rarity = UltimoRefugio.Weapons.WeaponNames.RarityOf((uint)weapon),
                    Detail = $"{ammo} balas" });
            }
            if (_gear.Worn != null)
                items.Add(new BagItem { Kind = BagKind.Pack, Category = UltimoRefugio.Items.ItemCategory.Backpack, Count = 1, Icon = _gear.Worn.Id,
                    Rarity = _gear.Worn.Rarity, UnitWeight = 0f, Detail = "Puesta: " + BackpackTypes.Describe(_gear.Worn.Id), Label = $"{_gear.Worn.Name} (puesta)  [{UltimoRefugio.Items.RarityInfo.Name(_gear.Worn.Rarity)}]" });
            uint held = Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON, player);
            foreach (var (itemId, component) in UltimoRefugio.Weapons.Attachments.Worn(player, held))
                items.Add(new BagItem { Kind = BagKind.Accessory, Key = unchecked((int)component),
                    Category = UltimoRefugio.Items.ItemCategory.Attachment, Count = 1, Icon = itemId,
                    Rarity = UltimoRefugio.Items.ItemCatalog.Get(itemId).Rarity, Detail = "Montado en el arma",
                    Label = $"Quitar: {UltimoRefugio.Items.ItemCatalog.Get(itemId).Name}" });
            var slots = _inventory.Slots;
            for (int i = 0; i < slots.Size; i++)
                if (slots[i] != null)
                    items.Add(new BagItem { Kind = BagKind.Stack, Key = i, Label = Describe(slots[i]),
                        Icon = ItemIcons.Of(slots[i].Def), Category = slots[i].Def.Category, Rarity = slots[i].Def.Rarity, Count = slots[i].Count,
                        UnitWeight = slots[i].Def.Weight, State = StateTag(slots[i]), Detail = slots[i].Def.IsWeapon ? DescribeWeapon(slots[i]) : slots[i].Def.Category == UltimoRefugio.Items.ItemCategory.Backpack ? BackpackTypes.Describe(slots[i].Def.Id) : UltimoRefugio.Items.ItemCondition.Detail(slots[i]) });
            for (int i = 0; i < _closet.Stored.Count; i++)
                items.Add(new BagItem { Kind = BagKind.Clothing, Key = i, Label = _closet.Stored[i].Label,
                    Category = UltimoRefugio.Items.ItemCategory.Clothing, Count = 1, Icon = "cat_Clothing", Detail = $"Protección +{Clothing.ClothingProtection.Of(_closet.Stored[i])}% · {StateOf(_closet.Stored[i])} · se pone encima del aspecto" });
            return items;
        }

        private static string StateTag(UltimoRefugio.Items.ItemStack stack) =>
            stack.Condition >= 75 ? null : UltimoRefugio.Items.ItemCondition.Name(stack);

        private static string DescribeWeapon(UltimoRefugio.Items.ItemStack stack) =>
            $"Ranura {UltimoRefugio.Weapons.WeaponSlots.Label(UltimoRefugio.Weapons.WeaponNames.SlotOf(stack.Def.Weapon))} · {stack.Charge} balas";

        // El nombre que usa el propio juego, en el idioma en que esté puesto.
        private static string Name(WeaponHash weapon)
        {
            var label = Weapon.GetDisplayNameFromHash(weapon);
            var name = string.IsNullOrEmpty(label) ? null : Game.GetLocalizedString(label);
            return string.IsNullOrEmpty(name) ? weapon.ToString() : name;
        }

        private static string Describe(UltimoRefugio.Items.ItemStack stack) =>
            (stack.Count > 1 ? $"{stack.Def.Name}  x{stack.Count}" : stack.Def.Name)
            + $"  [{UltimoRefugio.Items.RarityInfo.Name(stack.Def.Rarity)}]";
    }
}
