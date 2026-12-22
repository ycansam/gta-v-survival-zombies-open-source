using GTA;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Items;

namespace UltimoRefugio.Bag
{
    /// <summary>
    /// Linterna con la luz ORIGINAL del juego (la del arma WEAPON_FLASHLIGHT), sin luz propia del mod.
    /// Se tiene si el arma está en el personaje o el objeto «flashlight» en la mochila. Con ella, la tecla
    /// <see cref="Controls.Flashlight"/> la enciende o apaga; encendida, se mantiene activa la luz nativa
    /// del arma con SET_FLASH_LIGHT_ACTIVE_HISTORY cada fotograma (así alumbra sin tener que apuntar).
    /// Interruptor «linterna_original»: apagado, el mod no toca nada.
    /// </summary>
    internal static class Torch
    {
        private static bool _wanted = true, _has;
        private static WeaponHash _fitted;

        /// <summary>Hay linterna (en el inventario o equipada) y el sistema está activo.</summary>
        public static bool Available => _has && Switches.On("linterna_original");

        /// <summary>Linterna encendida y a la vista (la usan la atmósfera y los infectados).</summary>
        public static bool IsOn(Ped ped) => Available && _wanted && !ped.IsInVehicle();

        public static void Toggle()
        {
            if (!Available) return;
            _wanted = !_wanted;
            GTA.UI.Screen.ShowSubtitle(_wanted ? "Linterna encendida" : "Linterna apagada", 1200);
        }

        /// <summary>Se llama en cada fotograma.</summary>
        public static void Update(Ped player, SlotInventory slots)
        {
            bool weapon = player.Weapons.HasWeapon(WeaponHash.Flashlight);
            _has = weapon || slots.Count("flashlight") > 0;
            if (!Switches.On("linterna_original") || !_has) return;
            // Solo en el inventario: se da el arma (sin equipar) para que exista la luz original.
            if (!weapon) player.Weapons.Give(WeaponHash.Flashlight, 1, false, false);
            if (player.IsInVehicle()) return;
            if (!_wanted) { Sync(player, false); return; }
            var current = player.Weapons.Current.Hash;
            // Manos vacías: la linterna en la mano. Con otra arma: se le monta el accesorio de linterna del propio juego (una vez por arma).
            if (current == WeaponHash.Unarmed) player.Weapons.Select(WeaponHash.Flashlight);
            else if (current != WeaponHash.Flashlight && current != _fitted) { Fit(player, current); _fitted = current; }
            Sync(player, true);
        }

        private static int _pulseAt;

        // SET_FLASH_LIGHT_ACTIVE_HISTORY solo anota el estado y no enciende la luz. La luz se conmuta con el mismo control que usa el
        // jugador (H a pie, INPUT_VEH_HEADLIGHT): se lee IS_FLASH_LIGHT_ON y, si no coincide con lo deseado, se pulsa un fotograma.
        private static void Sync(Ped player, bool want)
        {
            bool on = Function.Call<bool>(Hash.IS_FLASH_LIGHT_ON, player);
            if (on == want) { _pulseAt = 0; return; }
            if (Game.GameTime < _pulseAt) return;
            _pulseAt = Game.GameTime + 700;
            Function.Call(Hash.SET_CONTROL_VALUE_NEXT_FRAME, 0, (int)Control.VehicleHeadlight, 1f);
        }

        private static readonly WeaponComponentHash[] FlashParts =
            { WeaponComponentHash.AtArFlsh, WeaponComponentHash.AtPiFlsh, WeaponComponentHash.AtPiFlsh02, WeaponComponentHash.AtPiFlsh03 };

        // El accesorio de linterna de cada arma tiene un componente distinto: se prueba el que acepte esa arma.
        private static void Fit(Ped player, WeaponHash weapon)
        {
            foreach (var part in FlashParts)
            {
                if (!Function.Call<bool>(Hash.DOES_WEAPON_TAKE_WEAPON_COMPONENT, (uint)weapon, (uint)part)) continue;
                if (!Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON_COMPONENT, player, (uint)weapon, (uint)part))
                    Function.Call(Hash.GIVE_WEAPON_COMPONENT_TO_PED, player, (uint)weapon, (uint)part);
                return;
            }
        }
    }
}
