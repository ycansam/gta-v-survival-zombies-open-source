using GTA;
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

        public static string Give(LootKind kind, Ped player, Inventory inventory)
        {
            switch (kind)
            {
                case LootKind.Comida:
                    inventory.Food += 2;
                    inventory.Water += 2;
                    return "comida y agua";
                case LootKind.Medicinas:
                    inventory.Medicine += 2;
                    player.Armor = System.Math.Min(100, player.Armor + 10);
                    return "medicinas y vendas";
                case LootKind.Armas: return Arm(player, Shop);
                case LootKind.Policia:
                    player.Armor = System.Math.Min(100, player.Armor + 50);
                    return Arm(player, Station) + " y un chaleco";
                case LootKind.Militar:
                    player.Armor = 100;
                    return Arm(player, Army) + " y blindaje";
                default:
                    inventory.Materials += 4;
                    if (Spawn.Next(0, 2) != 0) return "materiales";
                    inventory.Fuel += 1;
                    return "materiales y una garrafa";
            }
        }

        private static string Arm(Ped player, (WeaponHash Weapon, int Ammo, string Name)[] options)
        {
            var (weapon, ammo, name) = options[Spawn.Next(0, options.Length)];
            player.Weapons.Give(weapon, ammo, false, true);
            return name;
        }
    }
}
