using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Convoys;

namespace UltimoRefugio.Survivors
{
    /// <summary>
    /// Todos los que defienden a los demás (militares, SWAT, policías, marines, ops negros; los de cualquier grupo del mod) con las mismas reglas:
    /// combaten con cobertura y desplazamientos, no disparan si algo se interpone (buscan otro sitio) y se anota si alguno
    /// se teletransporta (salto grande de posición), para poder cazarlo.
    /// </summary>
    internal sealed class Defenders
    {
        private const float Reach = 90f, Sight = 45f, Jump = 6f;
        private const int EvalMs = 600;

        private static readonly HashSet<int> Models = new HashSet<int>(new[]
        {
            "s_m_y_marine_01", "s_m_y_marine_02", "s_m_y_marine_03", "s_m_m_marine_01", "s_m_m_marine_02", "s_m_y_blackops_01", "s_m_y_blackops_02",
            "s_m_y_blackops_03", "s_m_y_armymech_01", "s_m_y_swat_01", "s_m_y_cop_01", "s_f_y_cop_01", "s_m_y_sheriff_01", "s_f_y_sheriff_01",
            "s_m_y_hwaycop_01", "s_m_m_ciasec_01", "s_m_m_fibsec_01", "s_m_y_ranger_01", "s_m_m_security_01", "csb_cop"
        }.Select(Game.GenerateHash));

        private sealed class State
        {
            public Vector3 Last, Home;
            public int LastAt, NextEval, MovedUntil;
            public bool Tuned;
        }

        private readonly Dictionary<int, State> _state = new Dictionary<int, State>();
        private int _scanAt, _cleanAt;

        public static bool IsDefender(Ped ped) => ped != null && (Models.Contains(ped.Model.Hash) || Escort.IsMember(ped));

        public void Update(Ped player, IEnumerable<Ped> infected)
        {
            int now = Game.GameTime;
            var hostile = infected.Where(p => p != null && p.Exists() && !p.IsDead).ToList();
            if (now >= _cleanAt)
            {
                _cleanAt = now + 20000;
                foreach (int key in _state.Keys.ToList()) if (!Function.Call<bool>(Hash.DOES_ENTITY_EXIST, key)) _state.Remove(key);
            }
            foreach (var ped in World.GetNearbyPeds(player.Position, Reach))
            {
                if (ped == player || !ped.Exists() || ped.IsDead || !ped.IsHuman || !IsDefender(ped) || ped.IsInVehicle()) continue;
                if (!_state.TryGetValue(ped.Handle, out var st))
                    _state[ped.Handle] = st = new State { Last = ped.Position, Home = ped.Position, LastAt = now, NextEval = now + 300 };
                if (!st.Tuned) { st.Tuned = true; Tactics.Lively(ped); }
                if (now < st.NextEval) continue;
                st.NextEval = now + EvalMs;
                // Salto de posición imposible a pie en 0,6 s: teletransporte (se anota, con quién y desde dónde).
                float moved = ped.Position.DistanceTo(st.Last);
                if (moved > Jump && now - st.LastAt < 1500 && !ped.IsRagdoll)
                    Diagnostics.StuckLog.Add(ped.Position, $"teletransporte: NPC armado {ped.Model.Hash} saltó {moved:0} m en {now - st.LastAt} ms desde ({st.Last.X:0},{st.Last.Y:0})");
                st.Last = ped.Position;
                st.LastAt = now;
                if (now < st.MovedUntil || hostile.Count == 0) continue;
                var near = hostile.Where(h => h.Position.DistanceTo(ped.Position) < Sight).OrderBy(h => h.Position.DistanceTo(ped.Position)).FirstOrDefault();
                if (near == null) continue;
                // Dispara a través de algo: no. Se detiene y busca otro sitio cercano desde el que sí lo vea.
                if (!GuardDuty.Clear(ped, ped.Position, near) && Function.Call<bool>(Hash.IS_PED_SHOOTING, ped))
                {
                    var spot = Tactics.FiringSpot(ped, near, st.Home, 3f, 8f, 14f);
                    Function.Call(Hash.CLEAR_PED_TASKS, ped);
                    if (spot is Vector3 where) Tactics.Go(ped, where, 3000);
                    st.MovedUntil = now + 3200;
                }
            }
        }
    }
}
