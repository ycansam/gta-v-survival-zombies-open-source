using System.Collections.Generic;
using GTA;
using UltimoRefugio.Items;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Resources
{
    /// <summary>Qué sale de una caja según el tipo de zona.</summary>
    internal static class LootTable
    {
        private static readonly LootRoller Roller = new LootRoller(() => Spawn.Range(0f, 1f));

        /// <summary>
        /// Sortea los objetos de la caja (se dejan en el suelo, no en la mochila); las zonas armadas
        /// traen además un arma segura. <paramref name="note"/> recoge el aviso del blindaje, si lo hay.
        /// </summary>
        public static List<ItemStack> Give(LootKind kind, Ped player, out string note)
        {
            var found = new List<ItemStack>();
            int rolls = Spawn.Next(2, 5);
            var place = PlaceOf(kind);
            for (int i = 0; i < rolls; i++)
            {
                var stack = Roller.Roll(place, group => CrateRules.Factor(place, group), QualityOf(kind));
                if (stack != null) found.Add(stack);
            }
            note = null;
            switch (kind)
            {
                case LootKind.Armas: AddWeapon(found, kind); break;
                case LootKind.Policia:
                    player.Armor = System.Math.Min(100, player.Armor + 50);
                    AddWeapon(found, kind);
                    note = "Encuentras un chaleco.";
                    break;
                case LootKind.Militar:
                    player.Armor = 100;
                    AddWeapon(found, kind);
                    if (Spawn.Next(0, 100) < 20) player.Weapons.Give(WeaponHash.Grenade, 3, false, true);
                    note = "Encuentras blindaje.";
                    break;
            }
            return found;
        }

        // Munición segura y un arma: cuerpo a cuerpo o pistola según los porcentajes; el resto, arma larga.
        private static void AddWeapon(List<ItemStack> found, LootKind kind)
        {
            var (melee, pistol) = CrateRules.WeaponShares(PlaceOf(kind));
            if (Roller.RollGroup(PlaceOf(kind), LootGroup.Ammo, QualityOf(kind)) is ItemStack ammo) found.Add(ammo);
            int roll = Spawn.Next(0, 100);
            var group = roll < melee ? LootGroup.Melee : roll < melee + pistol ? LootGroup.CommonGun : LootGroup.RareGun;
            var stack = Roller.RollGroup(PlaceOf(kind), group, QualityOf(kind));
            if (stack == null) return;
            if (group != LootGroup.Melee) stack.Charge = 24;
            found.Add(stack);
        }

        private static LootPlace PlaceOf(LootKind kind)
        {
            switch (kind)
            {
                case LootKind.Comida: return LootPlace.Supermarket;
                case LootKind.Medicinas: return LootPlace.Pharmacy;
                case LootKind.Hospital: return LootPlace.Hospital;
                case LootKind.Armas: return LootPlace.Armory;
                case LootKind.Policia: return LootPlace.Police;
                case LootKind.Militar: return LootPlace.Military;
                default: return LootPlace.Workshop;
            }
        }

        private static float QualityOf(LootKind kind) =>
            kind == LootKind.Militar ? 0.9f : kind == LootKind.Policia ? 0.6f : 0.3f;
    }
}
