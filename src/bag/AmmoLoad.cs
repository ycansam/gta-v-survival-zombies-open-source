using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using UltimoRefugio.Items;
using UltimoRefugio.Weapons;

namespace UltimoRefugio.Bag
{
    /// <summary>Carga el arma de fuego que se lleva con la munición de la mochila.</summary>
    internal static class AmmoLoad
    {
        /// <summary>Balas que da cada unidad y grupos de arma que la admiten.</summary>
        private static readonly Dictionary<string, (int Rounds, uint[] Groups)> Kinds = new Dictionary<string, (int, uint[])>
        {
            ["ammo_pistol"] = (4, new[] { 416676503u }),
            ["mag_pistol"] = (12, new[] { 416676503u }),
            ["mag_smg"] = (30, new[] { 3337201093u }),
            ["mag_rifle"] = (30, new[] { 970310034u, 1159398588u }),
            ["ammo_smg"] = (5, new[] { 3337201093u }),
            ["ammo_shotgun"] = (2, new[] { 860033945u }),
            ["ammo_rifle"] = (4, new[] { 970310034u, 1159398588u }),
            ["ammo_sniper"] = (1, new[] { 3082541095u }),
        };

        /// <summary>El arma que la recibiría (la de la mano si vale); 0 si no lleva ninguna compatible.</summary>
        public static uint WeaponFor(string itemId, Ped player)
        {
            if (!Kinds.TryGetValue(itemId, out var kind)) return 0;
            uint selected = Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON, player);
            if (kind.Groups.Contains(WeaponNames.Group(selected))) return selected;
            return WeaponNames.Known.FirstOrDefault(w => Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, player, w, false)
                && kind.Groups.Contains(WeaponNames.Group(w)));
        }

        /// <summary>Falso si no hay arma compatible (no se gasta nada).</summary>
        public static bool Load(string itemId, Ped player)
        {
            uint weapon = WeaponFor(itemId, player);
            if (weapon == 0) return false;
            Function.Call(Hash.ADD_AMMO_TO_PED, player, weapon, Kinds[itemId].Rounds);
            return true;
        }
    }
}
