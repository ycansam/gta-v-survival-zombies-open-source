using GTA;
using GTA.Native;

namespace UltimoRefugio.Character.FirstPerson
{
    /// <summary>Paso y esprint algo más vivos y una forma de andar más firme; todo reversible.</summary>
    internal sealed class AgileMovement
    {
        private float _sprintRate = 1f;
        private string _walk = "";
        private Ped _ped;
        private bool _rated;

        public void Apply(Ped player, FeelSettings settings)
        {
            _ped = player;
            // Agachado o malherido manda la animación del juego.
            bool plain = !Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, player)
                && player.Health >= player.MaxHealth * 0.25f;
            Walk(plain && Function.Call<bool>(Hash.IS_PED_MALE, player) ? settings.Walk : "");
            SprintRate(plain && settings.SprintRate > 1f ? settings.SprintRate : 1f);
            // Hay que repetirlo cada fotograma; al dejar de hacerlo vuelve solo, pero se fija 1 al salir.
            if (plain && settings.MoveRate > 1f && !player.IsRagdoll && !player.IsInMeleeCombat)
            {
                Function.Call(Hash.SET_PED_MOVE_RATE_OVERRIDE, player, settings.MoveRate);
                _rated = true;
            }
        }

        public void Restore()
        {
            if (_ped == null) return;
            Walk("");
            SprintRate(1f);
            if (_rated && _ped.Exists()) Function.Call(Hash.SET_PED_MOVE_RATE_OVERRIDE, _ped, 1f);
            _rated = false;
            _ped = null;
        }

        private void Walk(string clipset)
        {
            if (clipset == _walk || _ped == null || !_ped.Exists()) return;
            if (clipset.Length == 0) Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, _ped, 0.25f);
            else
            {
                Function.Call(Hash.REQUEST_ANIM_SET, clipset);
                if (!Function.Call<bool>(Hash.HAS_ANIM_SET_LOADED, clipset)) return;
                Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, _ped, clipset, 0.25f);
            }
            _walk = clipset;
        }

        private void SprintRate(float rate)
        {
            if (rate == _sprintRate) return;
            Function.Call(Hash.SET_RUN_SPRINT_MULTIPLIER_FOR_PLAYER, Game.Player, rate);
            _sprintRate = rate;
        }
    }
}
