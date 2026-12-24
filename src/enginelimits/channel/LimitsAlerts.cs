using System.Collections.Generic;

namespace UltimoRefugio.EngineLimits
{
    /// <summary>Qué hay de nuevo que avisar en una foto: cambio de estado, reservas casi llenas y creaciones fallidas.</summary>
    internal sealed class LimitsAlerts
    {
        public const int FullPercent = 95;
        private readonly HashSet<uint> _full = new HashSet<uint>();
        private readonly Dictionary<uint, uint> _failures = new Dictionary<uint, uint>();
        private bool _announced;
        private LimitsState _state;

        public IEnumerable<string> Scan(LimitsSnapshot snapshot)
        {
            var lines = new List<string>();
            if (!_announced || snapshot.State != _state)
            {
                _announced = true;
                _state = snapshot.State;
                lines.Add($"plugin: {LimitsText.State(snapshot.State)} {snapshot.Reason}".TrimEnd());
                lines.Add(LimitsText.Memory(snapshot));
            }
            foreach (var pool in snapshot.Pools)
            {
                if (pool.Percent >= FullPercent && _full.Add(pool.Hash))
                    lines.Add($"reserva casi llena: {pool.Label} {pool.Used}/{pool.CapReal}");
                _failures.TryGetValue(pool.Hash, out uint seen);
                if (pool.Failures <= seen) continue;
                _failures[pool.Hash] = pool.Failures;
                lines.Add($"límite alcanzado: {pool.Label} ha rechazado {pool.Failures} creaciones (capacidad {pool.CapReal})");
            }
            return lines;
        }
    }
}
