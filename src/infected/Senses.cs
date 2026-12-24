using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Infected
{
    /// <summary>A quién percibe cada infectado: lo que ve delante y lo que nota muy cerca.</summary>
    internal sealed class Senses
    {
        private const float DaySight = 32f, NightSight = 43f, CuriousSight = 1.5f;
        private const float HalfView = 0.57f;

        /// <summary>Hasta dónde te ven ahora (sin obstáculos, de frente), sin pasar de la correa.</summary>
        public static float SightRange(Ped player)
        {
            if (VehicleConcealment.Unseen(player)) return 0f;
            float range = (Night.Is ? NightSight : DaySight) * Presence.SightFactor(player) * StormCover.Sight;
            return System.Math.Min(System.Math.Min(range, VehicleConcealment.SightCap(player)), Leash.Reach(player, Night.Is));
        }

        /// <param name="quiet">Solo le ha notado de cerca: no da la voz a los demás.</param>
        public Ped Prey(InfectedPed hunter, Ped player, IReadOnlyList<Ped> survivors, Attention attention, float playerReach, out bool quiet)
        {
            quiet = false;
            bool night = Night.Is;
            float sight = (night ? NightSight : DaySight) * (hunter.Searching ? PursuitSettings.SearchSight : hunter.Curious ? CuriousSight : 1f) * StormCover.Sight;
            Ped best = null;
            float bestCost = float.MaxValue, bestDistance = 0f;
            bool found = false;
            var trail = hunter.Trail;
            foreach (var candidate in Candidates(player, survivors))
            {
                if (!candidate.Exists() || candidate.IsDead || SafeZones.Contains(candidate.Position)) continue;
                float distance = hunter.Ped.Position.DistanceTo(candidate.Position);
                // Renunciado o aturdido: al jugador no lo atiende más allá de ese alcance.
                if (candidate.Handle == player.Handle && distance > playerReach) continue;
                // Alertado: ya sabe que hay alguien dentro del vehículo (lo golpeó o lo tenía encima).
                bool aware = candidate.Handle == player.Handle && distance <= AlertedSet.PreyRange && AlertedSet.Is(hunter.Ped.Handle) && candidate.IsInVehicle();
                // Con el motor apagado y cristales sanos no ven dentro del vehículo.
                if (!aware && VehicleConcealment.Unseen(candidate)) continue;
                if (distance > Leash.Reach(candidate, night)) continue;
                float cost = attention.Cost(candidate, hunter.Target, distance);
                if (cost >= bestCost) continue;
                // Ciego (el jugador acaba de bajarse del coche): solo lo nota muy cerca o si lo tiene casi encima.
                bool blind = trail.Blind && candidate.Handle == player.Handle;
                float range = System.Math.Min(sight * Presence.SightFactor(candidate), VehicleConcealment.SightCap(candidate));
                // Notar sin ver y localizar un disparo son oído: las paredes de un interior los cortan.
                bool close = distance <= (blind ? 3f : Presence.NoticeRadius(candidate))
                    && Acoustics.Carries(candidate.Position, hunter.Ped.Position);
                bool seen = Sees(hunter.Ped, candidate, distance, blind ? System.Math.Min(range, 6f) : range);
                bool heard = distance <= Attention.ShotReach * StormCover.Hearing && attention.Shooting(candidate)
                    && Acoustics.Carries(candidate.Position, hunter.Ped.Position);
                bool touch = candidate.Handle == player.Handle && distance <= Trail.Touch;
                if (!seen && !close && !heard && !touch && !aware) continue;
                // Solo "notarlo" (sin verlo) da una pista con error; verlo, tocarlo o recibir un disparo, la posición exacta.
                bool sure = seen || heard || touch || aware || candidate.Handle != player.Handle;
                quiet = !seen && !heard;
                best = candidate;
                bestCost = cost;
                bestDistance = distance;
                found = sure;
                if (blind && sure) Diagnostics.StuckLog.Add(hunter.Ped.Position, $"infectado {hunter.Ped.Handle}: te descubre estando ciego ({(seen ? "vista" : touch ? "contacto" : "disparo")}, {distance:0} m)");
            }
            if (best != null)
            {
                if (found) trail.Mark(best);
                else if (!trail.Hint(best, bestDistance)) best = null;
                if (best != null) return best;
            }
            quiet = false;
            // Hace un momento que lo vio: sigue su rastro un rato; sin verlo, solo hasta donde lo vio.
            var last = hunter.Target;
            if (last != null && last.Handle == player.Handle && hunter.Ped.Position.DistanceTo(last.Position) > playerReach) return null;
            return last != null && last.Exists() && !last.IsDead && !SafeZones.Contains(last.Position) && last.Handle == trail.For && !VehicleConcealment.Unseen(last, hunter.Ped.Handle) && (trail.Fresh || Perch.Above(hunter.Ped, last) && Game.GameTime - trail.SeenAt < PursuitSettings.AboveMemoryMs)
                && hunter.Ped.Position.DistanceTo(last.Position) < Leash.Reach(last, night) ? last : null;
        }

        private static IEnumerable<Ped> Candidates(Ped player, IReadOnlyList<Ped> survivors)
        {
            yield return player;
            // El perro compañero nunca es presa ni estímulo: ni vista ni oído.
            foreach (var survivor in survivors)
                if (!UltimoRefugio.Companion.DogIdentity.Is(survivor)) yield return survivor;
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
