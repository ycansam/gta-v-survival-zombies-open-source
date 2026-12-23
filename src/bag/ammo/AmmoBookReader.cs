using System.Collections.Generic;
using UltimoRefugio.Items;
using UltimoRefugio.Weapons;

namespace UltimoRefugio.Bag
{
    /// <summary>Arma el <see cref="AmmoBook"/> con lo que la mochila ya ha leído; no pregunta munición al juego.</summary>
    internal static class AmmoBookReader
    {
        public static AmmoBook Read(List<BagItem> items, SlotInventory slots)
        {
            var guns = new List<AmmoGun>();
            var stock = new List<AmmoStock>();
            foreach (var item in items)
            {
                if (item.Kind == BagKind.Weapon)
                    guns.Add(Gun(item, unchecked((uint)item.Key), item.Rounds));
                if (item.Kind != BagKind.Stack) continue;
                var stack = slots[item.Key];
                if (stack == null) continue;
                if (stack.Def.IsWeapon) guns.Add(Gun(item, stack.Def.Weapon, stack.Charge));
                else if (AmmoTable.OfItem(stack.Def.Id) != null) stock.Add(new AmmoStock { Slot = item.Key, ItemId = stack.Def.Id, Count = stack.Count });
            }
            return new AmmoBook(guns, stock);
        }

        private static AmmoGun Gun(BagItem item, uint weapon, int rounds) =>
            new AmmoGun { Kind = item.Kind, Key = item.Key, Group = WeaponNames.Group(weapon), Rounds = rounds, Name = item.Name };
    }
}
