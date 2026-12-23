using GTA;
using GTA.Native;

namespace UltimoRefugio.Character.FirstPerson
{
    /// <summary>
    /// A pie, el joystick decide: hasta el corte se camina y por encima se corre (simulando la A mantenida). Mientras el
    /// jugador pulsa la A se aparta, para que las pulsaciones repetidas sigan esprintando.
    /// </summary>
    internal sealed class StickRun
    {
        /// <summary>Hueco máximo entre pulsaciones de un mismo esprint.</summary>
        private const int TapGapMs = 700;
        /// <summary>Ritmos máximos del juego: 1 caminar, 3 sin límite.</summary>
        private const float WalkRatio = 1f, FreeRatio = 3f;
        /// <summary>Por debajo, el stick en reposo (holgura) no cuenta y no frena a quien juega con teclado.</summary>
        private const float DeadZone = 0.25f;
        private int _yieldUntil;
        private bool _capped;
        private readonly StickTrace _trace = new StickTrace();

        /// <summary>Llamada de cada fotograma; <paramref name="from"/> a 0 lo apaga.</summary>
        public void Apply(Ped player, float from)
        {
            Gamepad.Read(out bool a, out float tilt);
            if (a) _yieldUntil = Game.GameTime + TapGapMs;
            bool own = from > 0f && tilt > DeadZone && Game.GameTime >= _yieldUntil;
            Cap(player, own && tilt <= from);
            bool run = own && tilt > from && CanRun(player);
            // Dura solo un fotograma: al dejar de llamarla no queda nada que deshacer.
            if (run) Function.Call(Hash.SET_CONTROL_VALUE_NEXT_FRAME, 0, (int)Control.Sprint, 1f);
            _trace.Note(player, tilt, from, a, run, _capped);
        }

        private static bool CanRun(Ped player) =>
            !Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, player)
            && !Function.Call<bool>(Hash.IS_PLAYER_FREE_AIMING, Game.Player)
            && !player.IsRagdoll && !player.IsInMeleeCombat;

        private void Cap(Ped player, bool walk)
        {
            if (!walk && !_capped) return;
            Function.Call(Hash.SET_PED_MAX_MOVE_BLEND_RATIO, player, walk ? WalkRatio : FreeRatio);
            _capped = walk;
        }
    }
}
