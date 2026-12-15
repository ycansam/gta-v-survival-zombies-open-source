using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>Algunos golpes tiran al suelo; después hay un respiro para poder levantarse.</summary>
    internal sealed class Knockdown
    {
        private const int RestMs = 7000, DownMs = 1500;
        private int _nextAllowed;

        /// <summary>Verdadero si el golpe lo ha tumbado.</summary>
        public bool Try(Ped victim, Ped attacker, int chance)
        {
            if (Game.GameTime < _nextAllowed || victim.IsRagdoll || Spawn.Next(0, 100) >= chance) return false;
            _nextAllowed = Game.GameTime + RestMs;
            Function.Call(Hash.SET_PED_TO_RAGDOLL, victim, DownMs, DownMs + 1000, 0, false, false, false);
            // Cae hacia el lado contrario al atacante.
            var away = victim.Position - attacker.Position;
            away.Normalize();
            victim.ApplyForce(away * 4f + new Vector3(0f, 0f, 1f));
            return true;
        }
    }
}
