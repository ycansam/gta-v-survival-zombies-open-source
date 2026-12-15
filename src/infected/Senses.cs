using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Infected
{
    /// <summary>A quién percibe cada infectado: lo que ve delante y lo que nota muy cerca.</summary>
    internal sealed class Senses
    {
        private const float DaySight = 45f, NightSight = 60f, CuriousSight = 1.5f;
        private const float HalfView = 0.25f;
        private const int MemoryMs = 6000;

        /// <param name="quiet">Solo le ha notado de cerca: no da la voz a los demás.</param>
        public Ped Prey(InfectedPed hunter, Ped player, IReadOnlyList<Ped> survivors, out bool quiet)
        {
            quiet = false;
            bool night = Night.Is;
            float sight = (night ? NightSight : DaySight) * (hunter.Curious ? CuriousSight : 1f);
            Ped best = null;
            float bestDistance = float.MaxValue;
            foreach (var candidate in Candidates(player, survivors))
            {
                if (!candidate.Exists() || candidate.IsDead || Config.SafeZones.Contains(candidate.Position)) continue;
                float distance = hunter.Ped.Position.DistanceTo(candidate.Position);
                if (distance >= bestDistance || distance > Leash.Reach(candidate, night)) continue;
                bool close = distance <= Presence.StepRadius(candidate);
                bool seen = Sees(hunter.Ped, candidate, distance, sight * Presence.SightFactor(candidate));
                if (!seen && !close) continue;
                quiet = !seen;
                best = candidate;
                bestDistance = distance;
            }
            if (best != null)
            {
                hunter.SensedAt = Game.GameTime;
                return best;
            }
            // Una vez te han visto, siguen un rato aunque los pierdas de vista.
            var last = hunter.Target;
            return last != null && last.Exists() && !last.IsDead && !Config.SafeZones.Contains(last.Position) && (Game.GameTime - hunter.SensedAt < MemoryMs || Perch.Above(hunter.Ped, last))
                && hunter.Ped.Position.DistanceTo(last.Position) < Leash.Reach(last, night) ? last : null;
        }

        private static IEnumerable<Ped> Candidates(Ped player, IReadOnlyList<Ped> survivors)
        {
            yield return player;
            foreach (var survivor in survivors) yield return survivor;
        }

        private static bool Sees(Ped hunter, Ped target, float distance, float range)
        {
            if (distance > range) return false;
            var direction = target.Position - hunter.Position;
            direction.Normalize();
            return Vector3.Dot(hunter.ForwardVector, direction) > HalfView
                && Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, hunter, target, 17);
        }
    }
}
