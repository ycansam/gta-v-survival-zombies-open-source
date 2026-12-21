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
        private static readonly (WeaponHash Weapon, int Ammo, string Name)[] Shop =
        {
            (WeaponHash.Pistol, 48, "una pistola"), (WeaponHash.PumpShotgun, 24, "una escopeta"),
            (WeaponHash.MicroSMG, 90, "un subfusil"), (WeaponHash.Knife, 1, "un cuchillo"),
            (WeaponHash.Bat, 1, "un bate"),
        };
        private static readonly (WeaponHash Weapon, int Ammo, string Name)[] Station =
        {
            (WeaponHash.CombatPistol, 60, "una pistola de policía"), (WeaponHash.PumpShotgun, 32, "una escopeta"),
            (WeaponHash.SMG, 90, "un subfusil"), (WeaponHash.Nightstick, 1, "una porra"),
        };
        private static readonly (WeaponHash Weapon, int Ammo, string Name)[] Army =
        {
            (WeaponHash.CarbineRifle, 120, "una carabina"), (WeaponHash.AssaultRifle, 120, "un fusil de asalto"),
            (WeaponHash.SniperRifle, 20, "un fusil de precisión"), (WeaponHash.Grenade, 3, "granadas"),
            (WeaponHash.MG, 150, "una ametralladora"),
        };

        private static readonly LootRoller Roller = new LootRoller(() => Spawn.Range(0f, 1f));

        /// <summary>
        /// Sortea los objetos de la caja (se dejan en el suelo, no en la mochila) y, en zonas armadas,
        /// da además un arma. <paramref name="note"/> recoge el aviso del arma, si lo hay.
        /// </summary>
        public static List<ItemStack> Give(LootKind kind, Ped player, out string note)
        {
            var found = new List<ItemStack>();
            int rolls = Spawn.Next(2, 5);
            for (int i = 0; i < rolls; i++)
            {
                var stack = Roller.Roll(PlaceOf(kind), QualityOf(kind));
                if (stack != null) found.Add(stack);
            }
            note = null;
            switch (kind)
            {
                case LootKind.Armas: note = Arm(player, Shop); break;
                case LootKind.Policia:
                    player.Armor = System.Math.Min(100, player.Armor + 50);
                    note = Arm(player, Station) + " y un chaleco";
                    break;
                case LootKind.Militar:
                    player.Armor = 100;
                    note = Arm(player, Army) + " y blindaje";
                    break;
            }
            return found;
        }

        private static LootPlace PlaceOf(LootKind kind)
        {
            switch (kind)
            {
                case LootKind.Comida: return LootPlace.Supermarket;
                case LootKind.Medicinas: return LootPlace.Pharmacy;
                case LootKind.Hospital: return LootPlace.Hospital;
                case LootKind.Armas: return LootPlace.Shop;
                case LootKind.Policia: return LootPlace.Police;
                case LootKind.Militar: return LootPlace.Military;
                default: return LootPlace.Workshop;
            }
        }

        private static float QualityOf(LootKind kind) =>
            kind == LootKind.Militar ? 0.9f : kind == LootKind.Policia ? 0.6f : 0.3f;

        private static string Arm(Ped player, (WeaponHash Weapon, int Ammo, string Name)[] options)
        {
            var (weapon, ammo, name) = options[Spawn.Next(0, options.Length)];
            player.Weapons.Give(weapon, ammo, false, true);
            return name;
        }
    }
}
