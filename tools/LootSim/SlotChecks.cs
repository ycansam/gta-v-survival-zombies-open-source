using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Items;
using UltimoRefugio.Weapons;
using static UltimoRefugio.Weapons.WeaponSlots;

namespace LootSim
{
    /// <summary>Reglas de las ranuras de armas, sin juego.</summary>
    internal static class SlotChecks
    {
        public static void Run()
        {
            var cases = new (uint Hash, uint Group, WeaponSlot Slot)[]
            {
                (1, MeleeGroup, WeaponSlot.Melee), (Knuckle, 0, WeaponSlot.Melee), (2, PistolGroup, WeaponSlot.Pistol),
                (3, SmgGroup, WeaponSlot.Long), (4, RifleGroup, WeaponSlot.Long), (5, ShotgunGroup, WeaponSlot.Long),
                (6, SniperGroup, WeaponSlot.Long), (7, MgGroup, WeaponSlot.Long), (8, HeavyGroup, WeaponSlot.Special),
                (9, StunGroup, WeaponSlot.Special), (10, ThrownGroup, WeaponSlot.None), (Unarmed, 0, WeaponSlot.None),
                (Flashlight, MeleeGroup, WeaponSlot.None),
            };
            foreach (var c in cases) Checks.Expect(Of(c.Hash, c.Group) == c.Slot, $"ranura de {c.Hash}: {Of(c.Hash, c.Group)}");
            Checks.Expect(Flashlight == WeaponCatalog.Joaat("weapon_flashlight") && Knuckle == WeaponCatalog.Joaat("weapon_knuckle")
                && Unarmed == WeaponCatalog.Joaat("weapon_unarmed"), "hashes fijos de ranuras");
            Checks.Expect(Limited.Distinct().Count() == 4, "cuatro ranuras");
            Checks.Expect(Keep(new List<uint> { 1, 2 }, 1, 1) == 2, "se queda la nueva");
            Checks.Expect(Keep(new List<uint> { 1, 2, 3 }, 1, 3) == 3, "entre nuevas, la de la mano");
            Checks.Expect(Keep(new List<uint> { 1, 2 }, 0, 9) == 1, "mano fuera de la ranura");
            foreach (var def in WeaponCatalog.Items)
            {
                var bag = new SlotInventory(1, 100f);
                bool stowed = bag.TryAdd(new ItemStack(def) { Charge = 17, Attachments = "11+22" });
                var back = stowed ? ItemSerializer.Read(ItemSerializer.Write(bag[0])) : null;
                Checks.Expect(back != null && back.Charge == 17 && back.Attachments == "11+22", $"mochila con munición: {def.Id}");
            }
        }
    }
}
