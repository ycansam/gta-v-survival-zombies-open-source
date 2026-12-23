using System;
using System.Linq;
using GTA;
using GTA.Native;
using UltimoRefugio.Items;

namespace UltimoRefugio.Weapons
{
    /// <summary>Nombre, clase y rareza de un arma.</summary>
    internal static class WeaponNames
    {
        public static string Name(uint hash)
        {
            var known = WeaponCatalog.ByHash(hash);
            if (known != null) return known.Name;
            var label = Weapon.GetDisplayNameFromHash((WeaponHash)hash);
            var name = string.IsNullOrEmpty(label) ? null : Game.GetLocalizedString(label);
            return string.IsNullOrEmpty(name) ? ((WeaponHash)hash).ToString() : name;
        }

        private static readonly System.Collections.Generic.Dictionary<uint, uint> Groups = new System.Collections.Generic.Dictionary<uint, uint>();

        /// <summary>Grupo del arma; se recuerda, porque el sondeo del límite de armas lo pide cada pocos milisegundos.</summary>
        public static uint Group(uint hash)
        {
            if (!Groups.TryGetValue(hash, out uint group)) Groups[hash] = group = Function.Call<uint>(Hash.GET_WEAPONTYPE_GROUP, hash);
            return group;
        }

        private const uint MeleeGroup = WeaponSlots.MeleeGroup;

        /// <summary>Todas las armas que puede llevar el jugador: las del juego más las del catálogo.</summary>
        public static readonly uint[] Known = Enum.GetValues(typeof(WeaponHash)).Cast<WeaponHash>().Select(w => (uint)w)
            .Concat(WeaponCatalog.Items.Select(d => d.Weapon)).Distinct().ToArray();

        public static WeaponSlot SlotOf(uint hash) => WeaponSlots.Of(hash, Group(hash));

        /// <summary>Nombre del PNG del icono del arma según su clase.</summary>
        public static string IconOf(uint hash)
        {
            switch (Group(hash))
            {
                case 416676503: return "wpn_pistol";
                case 3337201093: return "wpn_smg";
                case 970310034: return "wpn_rifle";
                case 1159398588: return "wpn_mg";
                case 860033945: return "wpn_shotgun";
                case 3082541095: return "wpn_sniper";
                case 2725924767: return "wpn_heavy";
                case MeleeGroup: return "wpn_melee";
                default: return "cat_Weapon";
            }
        }

        public static Rarity RarityOf(uint hash)
        {
            var known = WeaponCatalog.ByHash(hash);
            if (known != null) return known.Rarity;
            switch (Group(hash))
            {
                case 416676503: return Rarity.Common;
                case 3337201093:
                case 860033945:
                case 690389602: return Rarity.Uncommon;
                case 970310034: return Rarity.Rare;
                case 1159398588:
                case 3082541095: return Rarity.Epic;
                case 2725924767: return Rarity.Legendary;
                default: return Rarity.Common;
            }
        }
    }
}
