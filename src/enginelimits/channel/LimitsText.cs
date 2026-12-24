using System.Linq;

namespace UltimoRefugio.EngineLimits
{
    /// <summary>La foto del plugin en texto, para registros y panel.</summary>
    internal static class LimitsText
    {
        private const int Worst = 3;

        public static string State(LimitsState state) =>
            state == LimitsState.Starting ? "arrancando" : state == LimitsState.Active ? "activo"
            : state == LimitsState.SafeMode ? "modo seguro (no amplía nada)" : state == LimitsState.Observing ? "solo observa" : "estado desconocido";

        public static string Memory(LimitsSnapshot s) =>
            $"memoria {Gb(s.PrivateBytes)} GB · VRAM {Gb(s.VramUsed)}/{Gb(s.VramBudget)} GB"
            + $" · heap {s.HeapOriginalMiB}->{s.HeapAppliedMiB} MiB · streaming {s.StreamOriginalMiB}->{s.StreamAppliedMiB} MiB";

        public static string Pool(PoolRow p) =>
            $"{p.Label}  {p.Used}/{p.CapReal} ({p.Percent}%)  orig {p.CapOriginal}  pico {p.Peak}  fallos {p.Failures}";

        public static string Line(LimitsSnapshot s)
        {
            if (s == null) return "limites: sin plugin ASI";
            var worst = s.Pools.OrderByDescending(p => p.Percent).Take(Worst).Select(p => $"{p.Label}={p.Used}/{p.CapReal}");
            return $"limites: {State(s.State)} {Memory(s)} reservas[{string.Join(" ", worst)}] fallos={s.Pools.Sum(p => (long)p.Failures)}";
        }

        public static string Gb(ulong bytes) => (bytes / 1073741824.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
