using System;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>Que un golpe se note: el cuerpo se encoge o trastabilla y el jugador lo siente.</summary>
    internal sealed class HitReaction
    {
        private const string Flinches = "melee@unarmed@streamed_core", Shoves = "reaction@shove";
        // Entre gesto y gesto: una horda no puede dejar al jugador sin poder defenderse.
        private const int RestMs = 1400, HeavyDamage = 10;
        private static readonly string[] Light = { "non_melee_damage_front", "hit_heavy_punch_a", "hit_heavy_punch_b" };

        private int _nextGesture;

        /// <summary>Se precargan para que el primer golpe ya reaccione.</summary>
        public void Preload()
        {
            Function.Call(Hash.REQUEST_ANIM_DICT, Flinches);
            Function.Call(Hash.REQUEST_ANIM_DICT, Shoves);
        }

        public void React(Ped victim, Ped attacker, int damage)
        {
            bool isPlayer = victim == Game.Player.Character;
            if (isPlayer) Feel(victim, damage);
            if (victim.IsInVehicle() || victim.IsRagdoll || isPlayer && Game.GameTime < _nextGesture) return;
            if (isPlayer) _nextGesture = Game.GameTime + RestMs;
            // Un golpe fuerte desequilibra todo el cuerpo; el resto sacude el tronco sin frenar.
            if (damage >= HeavyDamage) Play(victim, Shoves, Side(victim, attacker.Position), 900, 0);
            else Play(victim, Flinches, Light[Spawn.Next(0, Light.Length)], 600, 48);
        }

        private void Feel(Ped player, int damage)
        {
            Function.Call(Hash.SET_CONTROL_SHAKE, 0, damage >= HeavyDamage ? 400 : 180, 200);
            Function.Call(Hash.PLAY_PAIN, player, 6, 0f, 0);
        }

        private static string Side(Ped victim, Vector3 from)
        {
            var local = victim.GetPositionOffset(from);
            if (Math.Abs(local.Y) >= Math.Abs(local.X)) return local.Y > 0 ? "shoved_front" : "shoved_back";
            return local.X > 0 ? "shoved_right" : "shoved_left";
        }

        private static void Play(Ped ped, string dict, string name, int duration, int flags)
        {
            if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict))
                Function.Call(Hash.TASK_PLAY_ANIM, ped, dict, name, 8f, -4f, duration, flags, 0f, false, false, false);
        }
    }
}
