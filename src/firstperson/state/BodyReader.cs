using System;
using GTA;
using GTA.Native;

namespace UltimoRefugio.FirstPerson
{
    /// <summary>Lee el personaje y acumula el cansancio: sube esprintando y se recupera al parar.</summary>
    internal sealed class BodyReader
    {
        private const float TireSeconds = 14f, RecoverSeconds = 9f;
        private float _exertion;
        private int _readAt;

        public BodyState Read(Ped player, Vitals vitals, float seconds)
        {
            var gait = GaitOf(player);
            // Lo pasado en tercera persona cuenta como descanso al volver.
            float away = (Game.GameTime - _readAt) / 1000f;
            _readAt = Game.GameTime;
            if (away > 0.5f) _exertion -= away / RecoverSeconds;
            _exertion += gait == Gait.Sprint ? seconds / TireSeconds
                : gait == Gait.Run ? seconds / (TireSeconds * 4f)
                : -seconds / RecoverSeconds;
            _exertion = Math.Max(0f, Math.Min(1f, _exertion));
            return new BodyState
            {
                Gait = gait,
                // En GTA se muere al bajar de 100.
                Health = Math.Max(0f, Math.Min(1f, (player.Health - 100f) / Math.Max(1f, player.MaxHealth - 100f))),
                Load = vitals.Load,
                Exertion = _exertion,
                Starved = vitals.Food < 15f || vitals.Water < 15f,
                Aiming = Function.Call<bool>(Hash.IS_PLAYER_FREE_AIMING, Game.Player),
                Shooting = player.IsShooting,
                Busy = player.IsRagdoll || player.IsClimbing || player.IsSwimming
                    || Function.Call<bool>(Hash.IS_PED_JUMPING, player) || Function.Call<bool>(Hash.IS_PED_FALLING, player)
                    || Function.Call<bool>(Hash.IS_PED_VAULTING, player),
            };
        }

        public void Reset() => _exertion = 0f;

        private static Gait GaitOf(Ped player)
        {
            float speed = player.Speed;
            if (speed < 0.3f) return Gait.Still;
            if (Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, player)) return Gait.Crouch;
            if (player.IsSprinting) return Gait.Sprint;
            if (player.IsRunning) return Gait.Run;
            return speed < 1.1f ? Gait.Stroll : Gait.Walk;
        }
    }
}
