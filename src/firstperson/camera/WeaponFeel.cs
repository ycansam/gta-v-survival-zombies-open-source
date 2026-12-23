using GTA;

namespace UltimoRefugio.FirstPerson
{
    /// <summary>Cuánto pulsa y patea cada tipo de arma en la cámara. No toca daño, dispersión ni retroceso del juego.</summary>
    internal static class WeaponFeel
    {
        public static (float Sway, float Kick) Of(Ped player)
        {
            var weapon = player.Weapons.Current;
            if (weapon.Hash == WeaponHash.Unarmed) return (0f, 0f);
            switch (weapon.Group)
            {
                case WeaponGroup.Pistol: return (0.10f, 0.06f);
                case WeaponGroup.SMG: return (0.12f, 0.05f);
                case WeaponGroup.AssaultRifle: return (0.16f, 0.08f);
                case WeaponGroup.Shotgun: return (0.18f, 0.18f);
                case WeaponGroup.Sniper: return (0.24f, 0.2f);
                case WeaponGroup.MG: return (0.26f, 0.09f);
                case WeaponGroup.Heavy: return (0.3f, 0.2f);
                case WeaponGroup.Melee:
                    // Lo improvisado (bate, palanca, machete) pesa más que una hoja corta o una botella.
                    bool blade = weapon.Hash == WeaponHash.Knife || weapon.Hash == WeaponHash.Dagger
                        || weapon.Hash == WeaponHash.SwitchBlade || weapon.Hash == WeaponHash.KnuckleDuster
                        || weapon.Hash == WeaponHash.Bottle || weapon.Hash == WeaponHash.Flashlight;
                    return (blade ? 0.06f : 0.14f, 0f);
                default: return (0.08f, 0f);
            }
        }
    }
}
