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
            Function.Call(Hash.SET_FLASH_LIGHT_ACTIVE_HISTORY, player, _wanted && player.Weapons.Current.Hash == WeaponHash.Flashlight);
        }
    }
}
