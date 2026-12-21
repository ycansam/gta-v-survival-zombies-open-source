using GTA;
using GTA.Native;

namespace UltimoRefugio.Companion
{
    internal enum TetherAction { None, Run, Teleport }

    /// <summary>
    /// Qué hacer con un perro lejos del jugador. Solo se teletransporta fuera de su vista (a >45 m, o a >25 m sin
    /// avanzar 8 s); si lo ve, corre hasta él. Nunca mientras ataca a menos de 10 m del jugador.
    /// </summary>
    internal sealed class DogTether
    {
        private const float Far = 45f, StuckFar = 25f, StuckMove = 1f;
        private const int StuckMs = 8000;
        private GTA.Math.Vector3 _last;
        private int _sinceAt;

        public string Cause { get; private set; } = "";

        public void Reset(Ped dog) { _last = dog.Position; _sinceAt = Game.GameTime; }

        public TetherAction Evaluate(Ped dog, Ped player, bool attackingNear)
        {
            float d = dog.Position.DistanceTo(player.Position);
            if (attackingNear || d < StuckFar) { Reset(dog); return TetherAction.None; }
            if (d <= Far)
            {
                if (dog.Position.DistanceTo(_last) > StuckMove) { Reset(dog); return TetherAction.None; }
                if (Game.GameTime - _sinceAt <= StuckMs) return TetherAction.None;
                Cause = "atascado";
            }
            else Cause = "lejos";
            return Seen(dog, player) ? TetherAction.Run : TetherAction.Teleport;
        }

        public static bool Seen(Ped dog, Ped player) =>
            Function.Call<bool>(Hash.IS_ENTITY_ON_SCREEN, dog)
            && Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, player, dog, 17);
    }
}
