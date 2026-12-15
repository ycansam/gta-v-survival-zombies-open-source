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
        public const int Capacity = 20;

        private readonly Inventory _inventory;
        private readonly Closet _closet;

        public Backpack(Inventory inventory, Closet closet)
        {
            _inventory = inventory;
            _closet = closet;
        }

        public int Free(Ped player) => Math.Max(0, Capacity - Items(player).Count);

        public List<BagItem> Items(Ped player)
        {
            var items = new List<BagItem>();
            foreach (WeaponHash weapon in Enum.GetValues(typeof(WeaponHash)).Cast<WeaponHash>().Distinct())
            {
                if (weapon == WeaponHash.Unarmed || weapon == WeaponHash.Parachute
                    || !Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, player, (uint)weapon, false)) continue;
                int ammo = Function.Call<int>(Hash.GET_AMMO_IN_PED_WEAPON, player, (uint)weapon);
                items.Add(new BagItem { Kind = BagKind.Weapon, Key = unchecked((int)weapon),
                    Label = ammo > 1 ? $"{Name(weapon)}  ({ammo} balas)" : Name(weapon) });
            }
            Stacks(items, BagKind.Food, "Comida", _inventory.Food, 5);
            Stacks(items, BagKind.Water, "Agua", _inventory.Water, 5);
            Stacks(items, BagKind.Medicine, "Vendas y medicinas", _inventory.Medicine, 5);
            Stacks(items, BagKind.Materials, "Materiales", _inventory.Materials, 10);
            Stacks(items, BagKind.Fuel, "Garrafa de gasolina", _inventory.Fuel, 1);
            for (int i = 0; i < _closet.Stored.Count; i++)
                items.Add(new BagItem { Kind = BagKind.Clothing, Key = i, Label = _closet.Stored[i].Label });
            return items;
        }

        // El nombre que usa el propio juego, en el idioma en que esté puesto.
        private static string Name(WeaponHash weapon)
        {
            var label = Weapon.GetDisplayNameFromHash(weapon);
            var name = string.IsNullOrEmpty(label) ? null : Game.GetLocalizedString(label);
            return string.IsNullOrEmpty(name) ? weapon.ToString() : name;
        }

        private static void Stacks(List<BagItem> items, BagKind kind, string name, int count, int size)
        {
            for (; count > 0; count -= size)
                items.Add(new BagItem { Kind = kind, Label = size > 1 ? $"{name}  x{Math.Min(size, count)}" : name });
        }
    }
}
