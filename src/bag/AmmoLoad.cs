using System;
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
        /// <summary>El arma que la recibiría (la de la mano si vale); 0 si no lleva ninguna compatible.</summary>
        public static uint WeaponFor(string itemId, Ped player)
        {
            var kind = AmmoTable.OfItem(itemId);
            if (kind == null) return 0;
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
            Function.Call(Hash.ADD_AMMO_TO_PED, player, weapon, AmmoTable.RoundsPerUnit(itemId));
            return true;
        }
    }
}
