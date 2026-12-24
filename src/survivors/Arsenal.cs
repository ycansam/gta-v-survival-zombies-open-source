using System.Collections.Generic;
using System.Linq;
using GTA;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Survivors
{
    /// <summary>Qué arma lleva cada uno. Las de fuego son cosa de militares, bandidos y pocos civiles.</summary>
    internal static class Arsenal
    {
        private static readonly WeaponHash[] Melee =
        {
            WeaponHash.Bat, WeaponHash.Knife, WeaponHash.Machete, WeaponHash.Crowbar, WeaponHash.Hammer,
            WeaponHash.Hatchet, WeaponHash.GolfClub, WeaponHash.Wrench, WeaponHash.BattleAxe,
            WeaponHash.PoolCue, WeaponHash.SwitchBlade, WeaponHash.Nightstick, WeaponHash.Dagger,
            WeaponHash.Bottle, WeaponHash.KnuckleDuster, WeaponHash.Flashlight, WeaponHash.StoneHatchet,
        };
        private static readonly WeaponHash[] Pistols =
            { WeaponHash.Pistol, WeaponHash.CombatPistol, WeaponHash.VintagePistol, WeaponHash.Revolver, WeaponHash.SNSPistol };
        private static readonly WeaponHash[] Hunting =
            { WeaponHash.PumpShotgun, WeaponHash.SawnOffShotgun, WeaponHash.DoubleBarrelShotgun };
        private static readonly WeaponHash[] Army =
        {
            WeaponHash.CarbineRifle, WeaponHash.CarbineRifle, WeaponHash.SpecialCarbine, WeaponHash.AdvancedRifle,
            WeaponHash.SMG, WeaponHash.PumpShotgun, WeaponHash.MG, WeaponHash.MarksmanRifle,
        };

        // Quién lleva qué: el juego suelta o borra las armas al morir.
        private static readonly Dictionary<int, List<WeaponHash>> Carried = new Dictionary<int, List<WeaponHash>>();

        /// <summary>Pasa al jugador las armas de un cadáver; devuelve cuántas eran.</summary>
        public static int Loot(Ped body, Ped player, int room)
        {
            if (!Carried.TryGetValue(body.Handle, out var weapons)) return 0;
            // Lo que no cabe en la mochila se queda en el cuerpo.
            int taken = System.Math.Min(room, weapons.Count);
            foreach (var weapon in weapons.GetRange(0, taken)) player.Weapons.Give(weapon, Spawn.Next(8, 31), false, true);
            weapons.RemoveRange(0, taken);
            return taken;
        }

        /// <summary>Saca del cuerpo todas sus armas para mostrarlas en el menú de registro.</summary>
        public static List<WeaponHash> Withdraw(Ped body)
        {
            if (!Carried.TryGetValue(body.Handle, out var weapons)) return new List<WeaponHash>();
            var all = weapons.ToList();
            weapons.Clear();
            return all;
        }

        public static IEnumerable<WeaponHash> Peek(Ped body) =>
            Carried.TryGetValue(body.Handle, out var weapons) ? weapons : Enumerable.Empty<WeaponHash>();

        /// <summary>Cuerpo recargado: sustituye lo que hubiera apuntado con ese número.</summary>
        public static void Restore(Ped body, IEnumerable<WeaponHash> weapons)
        {
            Carried.Remove(body.Handle);
            var list = weapons.ToList();
            if (list.Count > 0) Carried[body.Handle] = list;
        }

        /// <summary>Devuelve al cuerpo las armas que el jugador no ha cogido.</summary>
        public static void Return(Ped body, IEnumerable<WeaponHash> weapons)
        {
            if (!Carried.TryGetValue(body.Handle, out var list)) Carried[body.Handle] = list = new List<WeaponHash>();
            list.AddRange(weapons);
        }

        private static readonly HashSet<WeaponHash> MeleeSet = new HashSet<WeaponHash>(Melee);

        /// <summary>Verdadero si lleva algún arma que no es blanca (los demás combaten cuerpo a cuerpo).</summary>
        public static bool HasFirearm(Ped ped) =>
            Carried.TryGetValue(ped.Handle, out var weapons) && weapons.Any(w => !MeleeSet.Contains(w));

        public static void Give(Ped ped, WeaponHash weapon, int ammo, bool inHand)
        {
            ped.Weapons.Give(weapon, ammo, inHand, true);
            if (!Carried.TryGetValue(ped.Handle, out var weapons)) Carried[ped.Handle] = weapons = new List<WeaponHash>();
            weapons.Add(weapon);
        }

        /// <summary>Civiles: 70 % arma blanca, 15 % nada y 15 % arma de fuego.</summary>
        public static void Civilian(Ped ped, bool inHand)
        {
            int roll = Spawn.Next(0, 100);
            if (roll >= 85) return;
            var pool = roll < 70 ? Melee : roll < 80 ? Pistols : Hunting;
            Give(ped, Pick(pool), 60, inHand);
        }

        /// <summary>Vecino o tendero: dentro del campamento solo se llevan armas blancas.</summary>
        public static void Settler(Ped ped)
        {
            if (Spawn.Next(0, 100) < 90) Give(ped, Pick(Melee), 1, false);
        }

        public static void Soldier(Ped ped)
        {
            Give(ped, Pick(Melee), 1, false);
            Give(ped, Pick(Pistols), 200, false);
            Give(ped, Pick(Army), 600, true);
        }

        private static WeaponHash Pick(WeaponHash[] pool) => pool[Spawn.Next(0, pool.Length)];
    }
}
