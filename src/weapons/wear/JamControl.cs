using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;
using GTA.UI;

namespace UltimoRefugio.Weapons
{
    /// <summary>Encasquillamiento de las armas en mal estado: el arma atascada no dispara hasta que se despeja con recargar.</summary>
    internal sealed class JamControl : UltimoRefugio.Actions.ILongAction
    {
        private const int ReloadControl = 45;
        private readonly HashSet<uint> _jammed = new HashSet<uint>();
        private readonly Random _random = new Random();
        private uint _clearing;
        private int _clearAt;
        public bool Working => _clearing != 0;

        public void Abort() => _clearing = 0;

        public void Update(Ped player)
        {
            uint weapon = Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON, player);
            var slot = WeaponNames.SlotOf(weapon);
            // Cambiar de arma a medio despejar lo deja sin hacer.
            if (_clearing != 0 && _clearing != weapon) _clearing = 0;
            if (slot == WeaponSlot.None || slot == WeaponSlot.Melee) return;
            if (!_jammed.Contains(weapon))
            {
                if (!Function.Call<bool>(Hash.IS_PED_SHOOTING, player)) return;
                if (_random.NextDouble() >= JamRule.Chance(WeaponWear.Get(weapon))) return;
                _jammed.Add(weapon);
                UltimoRefugio.Ui.Notices.Warn("¡Encasquillada!");
                return;
            }
            Function.Call(Hash.DISABLE_PLAYER_FIRING, Game.Player, true);
            if (_clearing == weapon)
            {
                if (Game.GameTime < _clearAt)
                {
                    float left = _clearAt - Game.GameTime;
                    // Sin Atrás: en teclado es el botón de apuntar. Se cancela actuando o cambiando de arma.
                    UltimoRefugio.Ui.ActionBar.Draw("Despejando el arma", left / 1000f, 1f - left / JamRule.ClearMs,
                        UltimoRefugio.Ui.InputGlyphs.Interact + " o cambiar de arma: cancelar");
                    return;
                }
                _clearing = 0;
                _jammed.Remove(weapon);
                return;
            }
            UltimoRefugio.Ui.Notices.Hint("Encasquillada: pulsa ~INPUT_RELOAD~ para despejarla");
            if (!Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, ReloadControl)) return;
            _clearing = weapon;
            _clearAt = Game.GameTime + JamRule.ClearMs;
        }
    }
}
