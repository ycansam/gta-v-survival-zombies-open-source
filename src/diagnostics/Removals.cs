using System.Collections.Generic;
using System.Linq;
using GTA;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>Deja constancia de cada personaje que el mod borra o suelta. Llamar antes de hacerlo.</summary>
    internal static class Removals
    {
        private const float Near = 60f;
        private const int SummaryEveryMs = 5000;
        private static readonly Dictionary<string, int> _far = new Dictionary<string, int>();
        private static int _nextSummary;

        public static void Log(string reason, Ped ped, bool chasing = false)
        {
            if (ped == null || !ped.Exists()) return;
            float d = ped.Position.DistanceTo(Game.Player.Character.Position);
            bool onScreen = ped.IsOnScreen, dead = ped.IsDead;
            if (onScreen || d < Near || chasing || dead)
            {
                StuckLog.Trace($"borrado motivo={reason} id={ped.Handle} d={d:0} pantalla={(onScreen ? 1 : 0)} muerto={(dead ? 1 : 0)} persigue={(chasing ? 1 : 0)} peds={World.GetAllPeds().Length}");
                return;
            }
            _far.TryGetValue(reason, out int count);
            _far[reason] = count + 1;
            if (Game.GameTime < _nextSummary) return;
            _nextSummary = Game.GameTime + SummaryEveryMs;
            StuckLog.Trace("borrados lejanos: " + string.Join(" ", _far.Select(p => $"{p.Key}={p.Value}")));
            _far.Clear();
        }
    }
}
