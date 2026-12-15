using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Survivors
{
    /// <summary>De vez en cuando alguien armado lanza algo contra un grupo de infectados.</summary>
    internal sealed class Grenadiers
    {
        private const int EveryMs = 2500, RestMs = 20000, PerThrower = 3;
        private const float Min = 11f, Max = 32f, Blast = 9f, PlayerSafe = 13f, Cluster = 5f;

        private readonly Dictionary<int, (int Thrown, int ReadyAt)> _used = new Dictionary<int, (int, int)>();
        private int _nextAt;

        /// <param name="throwers">Quién puede lanzar y qué: granadas los militares, cócteles los demás.</param>
        /// <param name="friends">Gente a la que no puede alcanzar la explosión.</param>
        public void Update(IEnumerable<(Ped Ped, WeaponHash What)> throwers, IEnumerable<Ped> infected,
            IEnumerable<Ped> friends, Ped player)
        {
            if (Game.GameTime < _nextAt) return;
            _nextAt = Game.GameTime + EveryMs + Spawn.Next(0, 1500);
            var zombies = infected.Where(z => z.Exists() && !z.IsDead).ToList();
            if (zombies.Count < 2) return;
            var safe = friends.Where(p => p.Exists() && !p.IsDead).ToList();
            foreach (var (ped, what) in throwers)
            {
                if (!ped.Exists() || ped.IsDead || ped.IsRagdoll || ped.IsInVehicle()) continue;
                _used.TryGetValue(ped.Handle, out var used);
                if (used.Thrown >= PerThrower || Game.GameTime < used.ReadyAt) continue;
                var target = zombies.FirstOrDefault(z => Worth(z, ped, player, zombies, safe));
                if (target == null) continue;
                _used[ped.Handle] = (used.Thrown + 1, Game.GameTime + RestMs);
                Throw(ped, what, target.Position);
                // Uno cada vez: una andanada arrasaría con todo.
                return;
            }
        }

        // Lejos para no volarse, con varios juntos y sin nadie propio en la explosión.
        private static bool Worth(Ped zombie, Ped thrower, Ped player, List<Ped> zombies, List<Ped> friends)
        {
            var at = zombie.Position;
            float distance = at.DistanceTo(thrower.Position);
            return distance > Min && distance < Max && at.DistanceTo(player.Position) > PlayerSafe
                && zombies.Any(o => o != zombie && o.Position.DistanceTo(at) < Cluster)
                && !friends.Any(f => f != thrower && f.Position.DistanceTo(at) < Blast)
                && Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, thrower, zombie, 17);
        }

        private static void Throw(Ped ped, WeaponHash what, Vector3 at)
        {
            ped.Weapons.Give(what, 1, true, true);
            Function.Call(Hash.SET_CURRENT_PED_WEAPON, ped, (uint)what, true);
            Function.Call(Hash.TASK_THROW_PROJECTILE, ped, at.X, at.Y, at.Z, 0, false);
        }
    }
}
