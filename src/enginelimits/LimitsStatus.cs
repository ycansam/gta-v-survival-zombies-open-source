using System.Collections.Generic;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.EngineLimits
{
    /// <summary>Última foto del plugin ASI, releída cada segundo; lo nuevo y grave se apunta en la traza.</summary>
    internal static class LimitsStatus
    {
        private const int EveryMs = 1000, Kept = 6;
        private static readonly LimitsReader Reader = new LimitsReader();
        private static readonly LimitsAlerts Alerts = new LimitsAlerts();
        private static readonly List<string> Recent = new List<string>();
        private static int _readAt, _next;

        /// <summary>Nulo si no hay plugin.</summary>
        public static LimitsSnapshot Current { get; private set; }

        public static IReadOnlyList<string> RecentAlerts => Recent;

        public static void Update(int now)
        {
            if (now < _next && now >= _readAt) return;
            _readAt = now;
            _next = now + EveryMs;
            Current = Reader.Read();
            if (Current == null) return;
            foreach (string line in Alerts.Scan(Current))
            {
                StuckLog.Trace("[limites] " + line);
                Recent.Add(line);
                if (Recent.Count > Kept) Recent.RemoveAt(0);
            }
        }

        public static string Summary() => LimitsText.Line(Current);
    }
}
