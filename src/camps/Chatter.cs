using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;

namespace UltimoRefugio.Camps
{
    /// <summary>Hablar con la gente del campamento: según quién es y lo que pasa.</summary>
    internal sealed class Chatter
    {
        private const float Reach = 2.2f, Danger = 25f;
        private const int LineMs = 5500;

        private readonly Dictionary<int, int> _said = new Dictionary<int, int>();
        private int _busyUntil;

        private static Ped InReach(Ped player, IEnumerable<Ped> people) => player.IsInVehicle() ? null
            : people.Where(p => p.Exists() && !p.IsDead && !p.IsInCombat && !Bedding.Lying(p) && p.Position.DistanceTo(player.Position) < Reach)
                .OrderBy(p => p.Position.DistanceTo(player.Position)).FirstOrDefault();

        public bool CanTalk(Ped player, IEnumerable<Ped> people) =>
            Game.GameTime >= _busyUntil && InReach(player, people) != null;

        /// <param name="guards">Los que vigilan hablan de su turno.</param>
        public bool Talk(Ped player, IEnumerable<Ped> people, IEnumerable<Ped> guards, IEnumerable<Ped> infected)
        {
            var ped = InReach(player, people);
            if (ped == null || Game.GameTime < _busyUntil) return false;
            bool guard = guards.Any(g => g.Handle == ped.Handle);
            bool threat = infected.Any(z => z.Exists() && !z.IsDead && z.Position.DistanceTo(ped.Position) < Danger);
            _said.TryGetValue(ped.Handle, out int times);
            _said[ped.Handle] = times + 1;

            var story = ChatLines.Stories[(uint)ped.Handle % (uint)ChatLines.Stories.Length];
            string line = threat ? Pick(ChatLines.Threat, times)
                : player.Health < player.MaxHealth * 3 / 4 && times == 0 ? Pick(ChatLines.Hurt, ped.Handle)
                : guard ? Pick(ChatLines.Guard, ped.Handle + times)
                : Scenario.Night.Is ? Pick(ChatLines.Night, ped.Handle + times)
                : Pick(story, times);
            Screen.ShowSubtitle(line, LineMs);
            _busyUntil = Game.GameTime + 2000;
            if (!threat) Face(ped, player, guard);
            return true;
        }

        private static string Pick(string[] lines, int index) => lines[(int)((uint)index % (uint)lines.Length)];

        // Se gira y gesticula mientras contesta; el guardia no abandona su puesto.
        private static void Face(Ped ped, Ped player, bool guard)
        {
            Function.Call(Hash.TASK_LOOK_AT_ENTITY, ped, player, LineMs, 2048, 3);
            if (guard) return;
            ped.Task.ClearAll();
            Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, ped, player, LineMs);
        }
    }
}
