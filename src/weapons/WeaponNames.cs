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

        private const uint MeleeGroup = 3566412244, FlashlightHash = 2343591895;

        /// <summary>Arma cuerpo a cuerpo que ocupa la casilla de melé. La linterna (herramienta del mod) y los puños no cuentan.</summary>
        public static bool IsMelee(uint hash) => hash != FlashlightHash && Group(hash) == MeleeGroup;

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

        /// <summary>Arma principal: de fuego. Cuerpo a cuerpo, arrojadizas y puños no cuentan.</summary>
        public static bool IsPrimary(uint hash)
        {
            switch (Group(hash))
            {
                case 416676503: // pistola
                case 3337201093: // subfusil
                case 970310034: // fusil
                case 1159398588: // ametralladora
                case 860033945: // escopeta
                case 3082541095: // francotirador
                case 2725924767: // pesada
                case 690389602: // táser
                    return true;
                default: return false;
            }
        }

        public static Rarity RarityOf(uint hash)
        {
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
