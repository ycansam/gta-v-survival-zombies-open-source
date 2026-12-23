using System.Collections.Generic;

namespace UltimoRefugio.Weapons
{
    internal enum WeaponSlot { None, Melee, Pistol, Long, Special }

    /// <summary>
    /// Reglas de las ranuras de armas (datos puros): una cuerpo a cuerpo, una pistola, una larga y una especial,
    /// sin que una ranura expulse a otra. Puños, linterna, arrojadizas y utensilios no tienen cupo.
    /// </summary>
    internal static class WeaponSlots
    {
        public const uint Unarmed = 2725352035, Flashlight = 2343591895, Knuckle = 3638508604;
        public const uint MeleeGroup = 3566412244, PistolGroup = 416676503, SmgGroup = 3337201093, RifleGroup = 970310034,
            MgGroup = 1159398588, ShotgunGroup = 860033945, SniperGroup = 3082541095, HeavyGroup = 2725924767,
            StunGroup = 690389602, ThrownGroup = 1548507267;

        public static readonly WeaponSlot[] Limited = { WeaponSlot.Melee, WeaponSlot.Pistol, WeaponSlot.Long, WeaponSlot.Special };

        public static WeaponSlot Of(uint hash, uint group)
        {
            if (hash == Unarmed || hash == Flashlight) return WeaponSlot.None;
            if (hash == Knuckle) return WeaponSlot.Melee;
            switch (group)
            {
                case MeleeGroup: return WeaponSlot.Melee;
                case PistolGroup: return WeaponSlot.Pistol;
                case SmgGroup:
                case RifleGroup:
                case MgGroup:
                case ShotgunGroup:
                case SniperGroup: return WeaponSlot.Long;
                case HeavyGroup:
                case StunGroup: return WeaponSlot.Special;
                default: return WeaponSlot.None;
            }
        }

        public static string Label(WeaponSlot slot)
        {
            switch (slot)
            {
                case WeaponSlot.Melee: return "Cuerpo a cuerpo";
                case WeaponSlot.Pistol: return "Pistola";
                case WeaponSlot.Long: return "Arma larga";
                case WeaponSlot.Special: return "Especial";
                default: return "Sin cupo";
            }
        }

        /// <summary>
        /// Con varias armas en una ranura, la que se queda: la nueva (la que no era <paramref name="current"/>);
        /// si hay varias nuevas, la de la mano. <paramref name="held"/> no puede estar vacía.
        /// </summary>
        public static uint Keep(IList<uint> held, uint current, uint selected)
        {
            var fresh = new List<uint>();
            foreach (uint weapon in held) if (weapon != current) fresh.Add(weapon);
            uint keep = fresh.Contains(selected) ? selected : fresh.Count > 0 ? fresh[0] : selected;
            return held.Contains(keep) ? keep : held[0];
        }
    }
}
