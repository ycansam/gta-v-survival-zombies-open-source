using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Survivors
{
    /// <summary>Los militares no esperan: van a por todo infectado que se acerque a su puesto.</summary>
    internal sealed class Sentries
    {
        // Disparan desde lejos, pero no persiguen más allá del alrededor de su puesto.
        private const float Range = 75f, Leash = 45f;
        // Con la defensa de refugio activa: mayor alcance y prioridad a lo que se acerca al puesto.
        private const float FarRange = 100f;

        private readonly Dictionary<int, Vector3> _posts = new Dictionary<int, Vector3>();
        private readonly HashSet<int> _away = new HashSet<int>();

        public void Update(IEnumerable<Ped> soldiers, IEnumerable<Ped> infected, RelationshipGroup loyal)
        {
            var enemies = infected.Where(p => p.Exists() && !p.IsDead).ToList();
            bool cover = UltimoRefugio.Diagnostics.Switches.On("defensa_refugio");
            float reach = cover ? FarRange : Range;
            foreach (var soldier in soldiers)
            {
                // En alarma contra el jugador manda la alarma.
                if (!soldier.Exists() || soldier.IsDead || soldier.IsInVehicle() || soldier.RelationshipGroup != loyal) continue;
                if (!_posts.TryGetValue(soldier.Handle, out var post))
                {
                    _posts[soldier.Handle] = post = soldier.Position;
                    Drill(soldier, cover);
                }
                if (soldier.IsInCombat && soldier.Position.DistanceTo(post) < Leash) continue;

                // Primero lo más cercano al puesto (lo que llega al perímetro).
                var target = enemies.Where(e => e.Position.DistanceTo(post) < reach)
                    .OrderBy(e => cover ? e.Position.DistanceTo(post) : e.Position.DistanceTo(soldier.Position)).FirstOrDefault();
                if (target != null && soldier.Position.DistanceTo(post) < Leash)
                {
                    soldier.Task.FightAgainst(target);
                    _away.Add(soldier.Handle);
                }
                else if (_away.Remove(soldier.Handle))
                {
                    soldier.Task.ClearAll();
                    Function.Call(Hash.TASK_GUARD_SPHERE_DEFENSIVE_AREA, soldier,
                        post.X, post.Y, post.Z, 0f, -1, post.X, post.Y, post.Z, 8f);
                }
            }
        }

        private static void Drill(Ped soldier, bool cover)
        {
            if (cover) Function.Call(Hash.SET_PED_COMBAT_RANGE, soldier, 2);
            soldier.BlockPermanentEvents = false;
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, soldier, 5, true);
            Function.Call(Hash.SET_PED_COMBAT_ABILITY, soldier, 2);
            UltimoRefugio.Survivors.Tactics.Lively(soldier);
            Function.Call(Hash.SET_PED_SEEING_RANGE, soldier, cover ? FarRange : Range);
            Function.Call(Hash.SET_PED_HEARING_RANGE, soldier, Range);
            Function.Call(Hash.SET_PED_ACCURACY, soldier, 45);
        }
    }
}
