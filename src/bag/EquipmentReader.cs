using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using UltimoRefugio.Character;
using UltimoRefugio.Weapons;

namespace UltimoRefugio.Bag
{
    /// <summary>Lee del personaje lo que lleva puesto y en las manos, en el orden fijo del maniquí.</summary>
    internal static class EquipmentReader
    {
        public const int WeaponRow = 6;

        public static List<EquipSlot> Read(Ped player, List<BagItem> items)
        {
            bool custom = Wardrobe.IsCustom;
            var slots = new List<EquipSlot>
            {
                Prop(player, "Gorro", "si_hat", 0, 0, 0),
                Prop(player, "Gafas", "si_glasses", 0, 1, 1),
                Prop(player, "Oído", "si_ears", 0, 2, 2),
                Comp(player, "Máscara", "si_mask", 0, 3, 1),
                Comp(player, "Camiseta", "si_top", 0, 4, custom ? 11 : 3),
                Comp(player, "Chaleco", "si_vest", 0, 5, 9),
                Prop(player, "Reloj", "si_watch", 1, 0, 6),
                new EquipSlot { Col = 1, Row = 1, Label = "Mochila", Icon = "si_backpack", Item = items.Where(i => i.Kind == BagKind.Pack).Select(i => (BagItem?)i).FirstOrDefault() },
                Comp(player, "Accesorio", "si_accessory", 1, 2, 7),
                Comp(player, "Pantalones", "si_pants", 1, 3, 4),
                Comp(player, "Calzado", "si_shoes", 1, 4, 6),
                Slot("Cuerpo a cuerpo", "Melé", "si_melee", 0, items, WeaponSlot.Melee),
                Slot("Pistola", "Pistola", "si_gun", 1, items, WeaponSlot.Pistol),
                Slot("Arma larga", "Larga", "si_gun", 2, items, WeaponSlot.Long),
                Slot("Especial", "Especial", "si_gun", 3, items, WeaponSlot.Special),
                Weapon("Linterna", "Linterna", "si_torch", 4, items, h => h == WeaponSlots.Flashlight),
                Weapon("Arrojadiza", "Arroj.", "si_thrown", 5, items, h => WeaponNames.Group(h) == WeaponSlots.ThrownGroup),
            };
            return slots;
        }

        private static EquipSlot Slot(string label, string caption, string icon, int col, List<BagItem> items, WeaponSlot slot) =>
            Weapon(label, caption, icon, col, items, h => WeaponNames.SlotOf(h) == slot);

        private static EquipSlot Weapon(string label, string caption, string icon, int col, List<BagItem> items, System.Func<uint, bool> match) =>
            new EquipSlot
            {
                Col = col, Row = WeaponRow, Label = label, Caption = caption, Icon = icon,
                Item = items.Where(i => i.Kind == BagKind.Weapon && match(unchecked((uint)i.Key))).Select(i => (BagItem?)i).FirstOrDefault(),
            };

        private static EquipSlot Prop(Ped ped, string label, string icon, int col, int row, int slot)
        {
            int drawable = Function.Call<int>(Hash.GET_PED_PROP_INDEX, ped, slot);
            string worn = drawable < 0 ? null
                : Clothing.GarmentNames.Of(true, slot, Wardrobe.IsCustom, drawable, Function.Call<int>(Hash.GET_PED_PROP_TEXTURE_INDEX, ped, slot));
            return new EquipSlot { Col = col, Row = row, Label = label, Icon = icon, Worn = worn, Prop = true, PedSlot = slot,
                Protection = worn == null ? 0 : Clothing.ClothingProtection.Worn(ped, true, slot) };
        }

        private static EquipSlot Comp(Ped ped, string label, string icon, int col, int row, int slot)
        {
            int drawable = Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, ped, slot);
            string worn = NakedLook.Is(ped, false, slot, drawable) ? null
                : Clothing.GarmentNames.Of(false, slot, Wardrobe.IsCustom, drawable, Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, ped, slot));
            return new EquipSlot { Col = col, Row = row, Label = label, Icon = icon, Worn = worn, PedSlot = slot,
                Protection = worn == null ? 0 : Clothing.ClothingProtection.Worn(ped, false, slot) };
        }
    }
}
