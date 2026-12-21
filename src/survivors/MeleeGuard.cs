using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Survivors
{
    /// <summary>
    /// Los de cuerpo a cuerpo de un refugio o campamento solo defienden dentro de su recinto: con ancla (centro y radio de guardia)
    /// no persiguen fuera; si se pasan del radio vuelven. Los infectados de fuera son cosa de los militares.
    /// </summary>
    internal sealed class MeleeGuard
    {
        // Ajustables.
        public const float CampRadius = 18f, TownRadius = 25f, BaseRadius = 25f, HomeRadius = 22f;
        private const float Margin = 4f, EngageSight = 14f, FindFactor = 1.6f;
        private const int CheckMs = 500, ReturnMs = 6000, EngageMs = 4000, MaxTries = 3;

        private sealed class State
        {
            public Vector3 Anchor;
            public float Radius;
            public int NextCheck, ReturnUntil, NextEngage, Tries;
            public bool Returning;
        }

        private readonly Dictionary<int, State> _state = new Dictionary<int, State>();
        private int _cleanAt;

        /// <param name="members">Gente del recinto (se descartan los que llevan arma de fuego y los que no son del bando).</param>
        /// <param name="hardy">Los que siempre plantan cara (nombrados).</param>
        public void Update(IEnumerable<Ped> members, IEnumerable<Ped> hardy, IEnumerable<Ped> infected,
            IEnumerable<Vector3> campCenters, RelationshipGroup loyal)
        {
            int now = Game.GameTime;
            if (now >= _cleanAt)
            {
                _cleanAt = now + 20000;
                foreach (int key in _state.Keys.ToList())
                    if (!Function.Call<bool>(Hash.DOES_ENTITY_EXIST, key)) _state.Remove(key);
            }
            var camps = campCenters.ToList();
            var enemies = infected.Where(p => p != null && p.Exists() && !p.IsDead).ToList();
            var brave = new HashSet<int>(hardy.Where(p => p != null).Select(p => p.Handle));
            foreach (var ped in members.Concat(hardy).Distinct())
            {
                if (ped == null || !ped.Exists() || ped.IsDead || ped.IsInVehicle() || ped.RelationshipGroup != loyal) continue;
                if (Arsenal.HasFirearm(ped)) continue;
                if (!_state.TryGetValue(ped.Handle, out var st))
                {
                    if (!Anchor(ped.Position, camps, out var anchor, out float radius)) continue;
                    _state[ped.Handle] = st = new State { Anchor = anchor, Radius = radius, NextCheck = now };
                    Function.Call(Hash.SET_PED_SPHERE_DEFENSIVE_AREA, ped, anchor.X, anchor.Y, anchor.Z, radius, false, false);
                    Function.Call(Hash.SET_PED_COMBAT_RANGE, ped, 0);
                    Function.Call(Hash.SET_PED_COMBAT_MOVEMENT, ped, 1);
                }
                if (now < st.NextCheck) continue;
                st.NextCheck = now + CheckMs;
                Check(ped, st, now, enemies, brave.Contains(ped.Handle) || Civilians.Fights(ped));
            }
        }

        private static void Check(Ped ped, State st, int now, List<Ped> enemies, bool fights)
        {
            float away = ped.Position.DistanceTo2D(st.Anchor);
            bool outside = away > st.Radius + Margin;
            // Su objetivo está fuera del recinto: no sale a por él.
            bool chasing = false;
            if (ped.IsInCombat)
            {
                int handle = Function.Call<int>(Hash.GET_PED_TARGET_FROM_COMBAT_PED, ped, 0);
                var target = handle != 0 ? Entity.FromHandle(handle) : null;
                chasing = target != null && target.Position.DistanceTo2D(st.Anchor) > st.Radius;
            }
            if (outside || chasing)
            {
                if (now < st.ReturnUntil && !chasing) return;
                if (++st.Tries > MaxTries && !ped.IsOnScreen)
                {
                    // Atascado fuera: se le devuelve sin que se vea.
                    if (Spawn.Ground(st.Anchor + new Vector3(2f, 0f, 0f), out var back)) ped.Position = back;
                    Reset(st);
                    return;
                }
                Function.Call(Hash.CLEAR_PED_TASKS, ped);
                var dir = ped.Position - st.Anchor;
                dir.Z = 0f;
                if (dir.Length() > 0.1f) dir.Normalize();
                var to = st.Anchor + dir * (st.Radius * 0.5f);
                Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, to.X, to.Y, st.Anchor.Z, 2f, ReturnMs, 1.5f, 0, 0f);
                st.Returning = true;
                st.ReturnUntil = now + ReturnMs;
                return;
            }
            if (st.Returning && now >= st.ReturnUntil)
            {
                // De vuelta dentro: merodea por el recinto en lugar de quedarse parado.
                Reset(st);
                Function.Call(Hash.TASK_WANDER_IN_AREA, ped, st.Anchor.X, st.Anchor.Y, st.Anchor.Z, st.Radius * 0.5f, 2f, 4f);
                return;
            }
            if (!fights || ped.IsInCombat || st.Returning || now < st.NextEngage || ped.IsFleeing) return;
            // Amenaza dentro del recinto y a la vista: se encara.
            var here = ped.Position;
            if (!enemies.Any(e => e.Position.DistanceTo2D(st.Anchor) < st.Radius && e.Position.DistanceTo(here) < EngageSight)) return;
            st.NextEngage = now + EngageMs;
            ped.BlockPermanentEvents = false;
            Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, ped, EngageSight, 0);
        }

        private static void Reset(State st)
        {
            st.Returning = false;
            st.Tries = 0;
            st.ReturnUntil = 0;
        }

        // El centro del recinto en el que nació el personaje y su radio de guardia.
        private static bool Anchor(Vector3 at, List<Vector3> camps, out Vector3 anchor, out float radius)
        {
            var best = new List<(Vector3 At, float Radius)>();
            best.AddRange(camps.Select(c => (c, CampRadius)));
            best.AddRange(StrongholdSettings.All.Select(s => (s.Center, TownRadius)));
            best.AddRange(OutpostSettings.All.Select(o => (o.Position, BaseRadius)));
            if (SafeZones.Home is Vector3 home) best.Add((home, HomeRadius));
            anchor = at;
            radius = CampRadius;
            float nearest = float.MaxValue;
            foreach (var (c, r) in best)
            {
                float d = c.DistanceTo2D(at);
                if (d > r * FindFactor || d >= nearest) continue;
                nearest = d;
                anchor = c;
                radius = r;
            }
            return nearest < float.MaxValue;
        }
    }
}
