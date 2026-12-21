using System;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;

namespace UltimoRefugio.Bag
{
    /// <summary>Qué pasa al usar o tirar lo que hay en un hueco.</summary>
    internal sealed class ItemActions
    {
        private const int Healing = 50;

        private readonly Inventory _inventory;
        private readonly Needs _needs;
        private readonly Closet _closet;
        private readonly UltimoRefugio.Weapons.WorldWeapons _world;
        private readonly UltimoRefugio.Items.WorldItems _items;
        private readonly BackpackGear _gear;

        public ItemActions(Inventory inventory, Needs needs, Closet closet, UltimoRefugio.Weapons.WorldWeapons world, UltimoRefugio.Items.WorldItems items, BackpackGear gear)
        {
            _gear = gear;
            _world = world;
            _items = items;
            _inventory = inventory;
            _needs = needs;
            _closet = closet;
        }

        public void Use(BagItem item, Ped player)
        {
            switch (item.Kind)
            {
                case BagKind.Weapon:
                    Function.Call(Hash.SET_CURRENT_PED_WEAPON, player, unchecked((uint)item.Key), true);
                    break;
                case BagKind.Stack:
                    UseStack(item.Key, player);
                    break;
                case BagKind.Accessory:
                    Detach(unchecked((uint)item.Key), player);
                    break;
                case BagKind.Pack:
                    if (!_gear.Remove(player)) Notification.Show("Vacía antes la mochila: no cabría lo que llevas.");
                    break;
                case BagKind.Clothing:
                    if (!_closet.Wear(item.Key, player)) Notification.Show("Eso no te vale con este cuerpo.");
                    break;
                default:
                    Notification.Show("Ahora no hace falta.");
                    break;
            }
        }

        /// <summary>Tira una unidad.</summary>
        public void Drop(BagItem item, Ped player)
        {
            switch (item.Kind)
            {
                case BagKind.Weapon:
                    uint gun = unchecked((uint)item.Key);
                    _world.Drop(UltimoRefugio.Weapons.WeaponData.Capture(player, gun), player);
                    Function.Call(Hash.REMOVE_WEAPON_FROM_PED, player, gun);
                    break;
                case BagKind.Stack:
                    var thrown = _inventory.Slots.Take(item.Key, 1);
                    _items.Drop(thrown, player.Position + player.ForwardVector * 0.9f - new GTA.Math.Vector3(0f, 0f, 0.9f));
                    break;
                case BagKind.Clothing: _closet.Discard(item.Key); break;
            }
        }

        /// <summary>Tira todo el montón del hueco.</summary>
        public void DropAll(BagItem item, Ped player)
        {
            if (item.Kind != BagKind.Stack) { Drop(item, player); return; }
            var thrown = _inventory.Slots.Take(item.Key, item.Count);
            _items.Drop(thrown, player.Position + player.ForwardVector * 0.9f - new GTA.Math.Vector3(0f, 0f, 0.9f));
        }

        /// <summary>Se desarma sin tirar el arma.</summary>
        public void Holster(Ped player) =>
            Function.Call(Hash.SET_CURRENT_PED_WEAPON, player, unchecked((uint)WeaponHash.Unarmed), true);

        private void UseStack(int slot, Ped player)
        {
            var stack = _inventory.Slots[slot];
            if (stack == null) return;
            bool used;
            switch (stack.Def.Category)
            {
                case ItemCategory.Food when _needs.Food < 95f:
                    _needs.Food = Math.Min(100f, _needs.Food + NeedsSettings.FoodPortion);
                    used = true;
                    break;
                case ItemCategory.Drink when _needs.Water < 95f:
                    _needs.Water = Math.Min(100f, _needs.Water + NeedsSettings.WaterPortion);
                    used = true;
                    break;
                case ItemCategory.Medicine when player.Health < player.MaxHealth:
                    player.Health = Math.Min(player.MaxHealth, player.Health + Healing);
                    used = true;
                    break;
                case ItemCategory.Attachment:
                    if (!Attach(stack, player)) return;
                    used = true;
                    break;
                case ItemCategory.Backpack:
                    if (!_gear.Equip(slot, player)) Notification.Show("Vacía antes la mochila puesta: no cabría lo que llevas.");
                    return;
                default:
                    Notification.Show("Ahora no hace falta.");
                    return;
            }
            if (used) _inventory.Slots.Take(slot, 1);
        }

        // Un accesorio solo se monta en el arma de la mano si ese arma lo admite.
        private bool Attach(ItemStack stack, Ped player)
        {
            uint weapon = Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON, player);
            uint component = UltimoRefugio.Weapons.Attachments.ComponentFor(stack.Def.Id, weapon);
            if (weapon == 0 || component == 0)
            {
                Notification.Show("Este arma no admite ese accesorio.");
                return false;
            }
            if (Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON_COMPONENT, player, weapon, component))
            {
                Notification.Show("Ya lo lleva puesto.");
                return false;
            }
            Function.Call(Hash.GIVE_WEAPON_COMPONENT_TO_PED, player, weapon, component);
            return true;
        }

        private void Detach(uint component, Ped player)
        {
            uint weapon = Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON, player);
            var worn = UltimoRefugio.Weapons.Attachments.Worn(player, weapon).FirstOrDefault(w => w.Component == component);
            if (worn.ItemId == null) return;
            var back = new ItemStack(ItemCatalog.Get(worn.ItemId));
            if (!_inventory.Slots.TryAdd(back))
            {
                Notification.Show("No te cabe: haz sitio antes de quitarlo.");
                return;
            }
            Function.Call(Hash.REMOVE_WEAPON_COMPONENT_FROM_PED, player, weapon, component);
        }
    }
}
