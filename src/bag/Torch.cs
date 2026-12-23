using GTA;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Items;

namespace UltimoRefugio.Bag
{
    /// <summary>
    /// Linterna: se tiene si el arma está en el personaje o el objeto «flashlight» en la mochila. Con ella, la tecla
    /// <see cref="Controls.Flashlight"/> la enciende o apaga; el haz lo dibuja el mod cada fotograma, porque la luz
    /// del arma del juego solo se ve al apuntar. Interruptor «linterna_original»: apagado, el mod no toca nada.
    /// </summary>
    internal static class Torch
    {
        private static bool _wanted, _has, _raise;
        private static WeaponHash _fitted;

        /// <summary>Hay linterna (en el inventario o equipada) y el sistema está activo.</summary>
        public static bool Available => _has && Switches.On("linterna_original");

        /// <summary>Linterna encendida y a la vista (la usan la atmósfera y los infectados).</summary>
        public static bool IsOn(Ped ped) => Available && _wanted && !ped.IsInVehicle();

        public static void Toggle()
        {
            StuckLog.Trace($"linterna: pulsada tiene={_has} interruptor={Switches.On("linterna_original")} estaba={_wanted}");
            if (!Available) return;
            _wanted = !_wanted;
            _raise = _wanted;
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
            if (!_wanted) { TorchBeam.Draw(player, false); return; }
            var current = player.Weapons.Current.Hash;
            // Solo al encender: con las manos vacías se saca la linterna; después se puede guardar.
            if (_raise && current == WeaponHash.Unarmed) player.Weapons.Select(WeaponHash.Flashlight);
            else if (current != WeaponHash.Unarmed && current != WeaponHash.Flashlight && current != _fitted) { Fit(player, current); _fitted = current; }
            _raise = false;
            TorchBeam.Draw(player, true);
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
