using System.Linq;
using UltimoRefugio.Campaign;

namespace CampaignSim
{
    /// <summary>Jugador automático: hace en cada paso lo que haría una persona para cumplirlo.</summary>
    internal static class Player
    {
        public static void Act(CampaignRunner runner, FakeStage stage)
        {
            stage.Press = false;
            var mission = runner.Current;
            if (mission == null) return;
            if (runner.Progress.State == CampaignState.Waiting)
            {
                if (mission.Start is Spot start) { stage.Position = start; stage.Press = true; }
                return;
            }
            stage.Mission = mission.Number;
            if (runner.Step < 0) return;
            var step = mission.Steps[runner.Step];
            stage.Where = $"misión {mission.Number}, paso {runner.Step} ({step.GetType().Name})";
            switch (step)
            {
                case Go go: stage.Vehicle = null; stage.Position = go.To; break;
                case Use use:
                    stage.Position = use.Actor != null && stage.Cast.TryGetValue(use.Actor, out var who) ? who : use.At;
                    stage.Press = true;
                    break;
                case Search search:
                    // La búsqueda pide el punto más cercano: se va probando cada uno.
                    stage.Position = search.Clues[(int)(stage.Time * 2f) % search.Clues.Length].At;
                    stage.Press = true;
                    break;
                case Board board: stage.Vehicle = board.Vehicle; break;
                case Escape escape: stage.Position = escape.From.Off(escape.Distance + 5f, 0f); break;
                case Clear clear:
                    if (stage.Groups.ContainsKey(clear.Group)) stage.Groups[clear.Group] = true;
                    break;
                case Tail tail:
                    if (stage.Cast.TryGetValue(tail.Vehicle, out var convoy)) stage.Position = convoy.Off(-40f, 0f);
                    break;
                case Ride ride: stage.Vehicle = ride.Vehicle; break;
            }
        }
    }
}
