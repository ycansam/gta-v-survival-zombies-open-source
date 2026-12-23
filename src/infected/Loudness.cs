using GTA;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Infected
{
    /// <summary>Hasta dónde se oye un disparo según el arma.</summary>
    internal static class Loudness
    {
        public static float Of(Ped shooter)
        {
            if (Function.Call<bool>(Hash.IS_PED_CURRENT_WEAPON_SILENCED, shooter)) return NoiseSettings.Silenced;
            switch (shooter.Weapons.Current.Group)
            {
                // Las explosiones de las granadas se detectan aparte.
                case WeaponGroup.Unarmed:
                case WeaponGroup.Melee:
                case WeaponGroup.Thrown:
                case WeaponGroup.PetrolCan:
                case WeaponGroup.FireExtinguisher:
                case WeaponGroup.Stungun: return 0f;
                case WeaponGroup.Pistol: return NoiseSettings.Pistol;
                case WeaponGroup.SMG: return NoiseSettings.Smg;
                case WeaponGroup.Shotgun: return NoiseSettings.Shotgun;
                case WeaponGroup.Sniper: return NoiseSettings.Sniper;
                case WeaponGroup.Heavy: return NoiseSettings.Explosion;
                default: return NoiseSettings.Rifle;
            }
        }
    }
}
