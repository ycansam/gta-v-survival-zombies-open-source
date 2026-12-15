using System;
using GTA;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Config;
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

        public ItemActions(Inventory inventory, Needs needs, Closet closet)
        {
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
                case BagKind.Food when _needs.Food < 95f && _inventory.TakeFood():
                    _needs.Food = Math.Min(100f, _needs.Food + NeedsSettings.FoodPortion);
                    break;
                case BagKind.Water when _needs.Water < 95f && _inventory.TakeWater():
                    _needs.Water = Math.Min(100f, _needs.Water + NeedsSettings.WaterPortion);
                    break;
                case BagKind.Medicine when player.Health < player.MaxHealth && _inventory.TakeMedicine():
                    player.Health = Math.Min(player.MaxHealth, player.Health + Healing);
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
                case BagKind.Weapon: Function.Call(Hash.REMOVE_WEAPON_FROM_PED, player, unchecked((uint)item.Key)); break;
                case BagKind.Food: _inventory.TakeFood(); break;
                case BagKind.Water: _inventory.TakeWater(); break;
                case BagKind.Medicine: _inventory.TakeMedicine(); break;
                case BagKind.Materials: _inventory.TakeMaterials(1); break;
                case BagKind.Fuel: _inventory.TakeFuel(); break;
                case BagKind.Clothing: _closet.Discard(item.Key); break;
            }
        }
    }
}
