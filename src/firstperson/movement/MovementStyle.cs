using GTA;
using GTA.Native;

namespace UltimoRefugio.FirstPerson
{
    /// <summary>Forma de andar y ritmo según herida, carga y cansancio; todo reversible.</summary>
    internal sealed class MovementStyle
    {
        private float _sprintRate = 1f;
        private string _walk = "";
        private Ped _ped;
        private bool _rated;

        public void Apply(Ped player, BodyState body, FirstPersonSettings settings)
        {
            _ped = player;
            // Agachado o trepando manda la animación del juego.
            bool plain = body.Gait != Gait.Crouch && !body.Busy;
            bool male = Function.Call<bool>(Hash.IS_PED_MALE, player);
            bool states = settings.MovementStates;
            string walk = "";
            float rate = settings.MoveRate, sprint = settings.SprintRate;
            if (states && body.Injured) { walk = male ? "move_m@injured" : "move_f@injured"; rate = 0.92f; sprint = 1f; }
            else if (states && body.Heavy) { walk = male ? "move_m@hobo@a" : ""; rate = 0.94f; sprint = 1f; }
            else if (states && body.Exhausted) { walk = male ? "move_m@buzzed" : ""; rate = 0.96f; sprint = 1f; }
            else if (male) walk = settings.Walk;

            Walk(plain ? walk : "");
            SprintRate(plain && sprint > 1f ? sprint : 1f);
            // Hay que repetirlo cada fotograma; al dejar de hacerlo vuelve solo, pero se fija 1 al salir.
            if (plain && rate != 1f && !player.IsInMeleeCombat)
            {
                Function.Call(Hash.SET_PED_MOVE_RATE_OVERRIDE, player, rate);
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
