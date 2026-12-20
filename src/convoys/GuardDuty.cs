using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Los militares de a pie mientras el camión descarga: se mueven libres a su alrededor, solo disparan a lo que
    /// ven de verdad (sin camión, muro o prop de por medio) y si no ven a nadie buscan un sitio desde donde sí.
    /// </summary>
    internal sealed class GuardDuty
    {
        private const int FullAuto = unchecked((int)0xC6EE6B4C);
        private const float Near = 8f, Roam = 14f, LaneSide = 3.5f, LaneAlong = 16f;
        private const int ReissueMs = 4000;
        private static readonly Random Dice = new Random();

        private enum Mode { Idle, Shoot, Kite, Move }

        // Cada militar tiene su carácter: el centinela no se aleja del camión, el flanqueador cambia de ángulo
        // y el explorador vigila el perímetro y dispara a lo más lejano.
        private enum Role { Sentinel, Flanker, Scout }

        private sealed class State
        {
            public Mode Mode;
            public Role Role;
            public int Target, IssuedAt, NextEval, NextWander, EvalMs, ReactAt, NextRelocate, NextCover;
        }

        private readonly Dictionary<int, State> _state = new Dictionary<int, State>();

        public void Reset() => _state.Clear();

        /// <summary>Tiene un objetivo a la vista y le está disparando.</summary>
        public bool Assigned(Ped soldier) => _state.TryGetValue(soldier.Handle, out var s) && (s.Mode == Mode.Shoot || s.Mode == Mode.Kite);

        /// <returns>Uno de los que están disparando, o nulo.</returns>
        public Ped Update(IEnumerable<Ped> soldiers, Vehicle truck, List<Ped> targets, Func<int, WeaponHash> weapon)
        {
            Ped firing = null;
            int now = Game.GameTime;
            var taken = new HashSet<int>();
            foreach (var soldier in soldiers)
            {
                if (!_state.TryGetValue(soldier.Handle, out var st))
                    _state[soldier.Handle] = st = new State
                    {
                        Role = (Role)(soldier.Handle % 3), EvalMs = Dice.Next(450, 1100), NextEval = now + Dice.Next(0, 600),
                        NextRelocate = now + Dice.Next(4000, 9000),
                    };
                if (now < st.NextEval && !LostSight(soldier, st, targets)) { if (Assigned(soldier)) { firing = soldier; taken.Add(st.Target); } continue; }
                st.NextEval = now + st.EvalMs;
                // Todos atienden lo que ataca al camión; después, cada uno a lo suyo: el explorador, al más lejano.
                var candidates = targets.OrderBy(Escort.Rank).ThenBy(t => t.Position.DistanceTo(truck.Position) < 6f ? 0 : 1)
                    .ThenBy(t => st.Role == Role.Scout ? -t.Position.DistanceTo(soldier.Position) : t.Position.DistanceTo(soldier.Position)).Take(6).ToList();
                var mine = candidates.Where(t => !taken.Contains(t.Handle) && Clear(soldier, soldier.Position, t)).Concat(candidates.Where(t => Clear(soldier, soldier.Position, t))).FirstOrDefault();
                if (mine != null)
                {
                    // Tarda un instante en reaccionar al ver a alguien nuevo, distinto en cada uno.
                    if (!Assigned(soldier) && st.ReactAt == 0) st.ReactAt = now + Dice.Next(150, 800);
                    if (now < st.ReactAt) continue;
                    st.ReactAt = 0;
                    taken.Add(mine.Handle);
                    firing = soldier;
                    if (Maneuver(soldier, st, mine, truck, now)) continue;
                    Attack(soldier, st, mine, truck, weapon(soldier.Handle), now);
                }
                else if (candidates.Count > 0) Reposition(soldier, st, candidates[0], truck, now);
                else Wander(soldier, st, truck, now);
            }
            return firing;
        }

        // Herido, se cubre tras el camión; el flanqueador, de vez en cuando, cambia de ángulo. Dispara de nuevo al terminar.
        private bool Maneuver(Ped soldier, State st, Ped target, Vehicle truck, int now)
        {
            if (soldier.Health < soldier.MaxHealth * 0.4f && now >= st.NextCover)
            {
                st.NextCover = now + 9000;
                var away = truck.Position - target.Position;
                away.Z = 0f;
                if (away.Length() > 1f)
                {
                    GoTo(soldier, st, truck.Position + away.Normalized * 3.5f, 2f, 2500, now);
                    return true;
                }
            }
            if (now >= st.NextRelocate && st.Mode == Mode.Shoot)
            {
                st.NextRelocate = now + Dice.Next(3500, 7500);
                double angle = Math.Atan2(soldier.Position.Y - truck.Position.Y, soldier.Position.X - truck.Position.X) + (Dice.Next(2) == 0 ? 1 : -1) * (0.9 + Dice.NextDouble() * 0.7);
                float radius = 7f + (float)Dice.NextDouble() * 5f;
                var spot = truck.Position + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * radius;
                if (Allowed(spot, truck) && Clear(soldier, spot, target))
                {
                    GoTo(soldier, st, spot, 1.6f, 3000, now);
                    return true;
                }
            }
            return false;
        }

        private static void GoTo(Ped soldier, State st, Vector3 spot, float speed, int ms, int now)
        {
            Function.Call(Hash.CLEAR_PED_TASKS, soldier);
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, soldier, spot.X, spot.Y, soldier.Position.Z, speed, ms, 1f, false, 0f);
            st.Mode = Mode.Move;
            st.Target = 0;
            st.NextEval = now + ms - 300;
        }

        // Si el objetivo que tenía ya no se ve, no espera al siguiente repaso.
        private bool LostSight(Ped soldier, State st, List<Ped> targets)
        {
            if (!Assigned(soldier)) return false;
            var target = targets.FirstOrDefault(t => t.Handle == st.Target);
            return target == null || !Clear(soldier, soldier.Position, target);
        }

        private static void Attack(Ped soldier, State st, Ped target, Vehicle truck, WeaponHash weapon, int now)
        {
            // Con uno encima retrocede hacia el camión sin dejar de disparar; si no, dispara sin parar a su objetivo.
            bool kite = soldier.Position.DistanceTo(target.Position) < Near && soldier.Position.DistanceTo2D(truck.Position) > 3.5f;
            var mode = kite ? Mode.Kite : Mode.Shoot;
            if (st.Mode == mode && st.Target == target.Handle && now - st.IssuedAt < ReissueMs) return;
            st.Mode = mode;
            st.Target = target.Handle;
            st.IssuedAt = now;
            Function.Call(Hash.SET_CURRENT_PED_WEAPON, soldier, (uint)weapon, true);
            if (kite) Function.Call(Hash.TASK_GO_TO_ENTITY_WHILE_AIMING_AT_ENTITY, soldier, truck, target, 1.6f, true, 3f, 2f, true, true, FullAuto);
            else Function.Call(Hash.TASK_SHOOT_AT_ENTITY, soldier, target, -1, FullAuto);
        }

        // No ve a ninguno: corre a un punto cercano al camión desde el que sí lo vea; sin hueco, no dispara.
        private void Reposition(Ped soldier, State st, Ped target, Vehicle truck, int now)
        {
            Vector3? best = null;
            float bestDistance = float.MaxValue;
            for (int k = 0; k < 12; k++)
            {
                double angle = k * Math.PI / 6.0;
                float radius = k % 2 == 0 ? 4f : 8f;
                var spot = soldier.Position + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * radius;
                if (!Allowed(spot, truck) || !Clear(soldier, spot, target)) continue;
                float d = spot.DistanceTo2D(soldier.Position);
                if (d < bestDistance) { bestDistance = d; best = spot; }
            }
            if (st.Mode != Mode.Idle) Function.Call(Hash.CLEAR_PED_TASKS, soldier);
            st.Mode = Mode.Move;
            st.Target = 0;
            if (best is Vector3 where)
            {
                Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, soldier, where.X, where.Y, soldier.Position.Z, 1f, 4000, 1f, false, 0f);
                st.NextEval = now + 1500;
            }
            else Wander(soldier, st, truck, now, true);
        }

        // Cada uno a su manera: el centinela, junto al camión; el flanqueador, en un círculo ancho; el explorador, con los prismáticos.
        private void Wander(Ped soldier, State st, Vehicle truck, int now, bool force = false)
        {
            if (Assigned(soldier) || st.Mode == Mode.Move && !force) Function.Call(Hash.CLEAR_PED_TASKS, soldier);
            if (!force && now < st.NextWander) { st.Mode = Mode.Idle; return; }
            st.Mode = Mode.Idle;
            st.NextWander = now + Dice.Next(5000, 13000);
            if (st.Role == Role.Scout && Dice.Next(3) == 0)
            {
                Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, soldier, "WORLD_HUMAN_BINOCULARS", 0, true);
                return;
            }
            float min = st.Role == Role.Sentinel ? 3.5f : st.Role == Role.Flanker ? 8f : 6f;
            float max = st.Role == Role.Sentinel ? 7f : st.Role == Role.Flanker ? Roam : Roam - 2f;
            for (int tries = 0; tries < 8; tries++)
            {
                double angle = Dice.NextDouble() * Math.PI * 2.0;
                float radius = min + (float)Dice.NextDouble() * (max - min);
                var spot = truck.Position + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * radius;
                if (!Allowed(spot, truck)) continue;
                Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, soldier, spot.X, spot.Y, truck.Position.Z, 1f, 8000, 1f, false, 0f);
                return;
            }
        }

        // Dentro del radio de guardia y fuera del carril por el que sale el camión.
        private static bool Allowed(Vector3 spot, Vehicle truck)
        {
            var offset = spot - truck.Position;
            if (offset.Length() > Roam + 4f) return false;
            var forward = truck.ForwardVector;
            float along = offset.X * forward.X + offset.Y * forward.Y;
            float side = Math.Abs(offset.X * forward.Y - offset.Y * forward.X);
            return !(side < LaneSide && Math.Abs(along) < LaneAlong);
        }

        // Línea de tiro (a la altura del pecho, para que conos y basura baja no la tapen) libre de mapa, vehículos (el propio camión también) y objetos entre el soldado y el objetivo.
        internal static bool Clear(Ped soldier, Vector3 from, Ped target)
        {
            var hit = World.Raycast(from + new Vector3(0f, 0f, 1.3f), target.Position + new Vector3(0f, 0f, 0.9f), (IntersectFlags)(1 | 2 | 16), soldier);
            return !hit.DidHit || hit.HitPosition.DistanceTo(target.Position) < 1.2f;
        }
    }
}
