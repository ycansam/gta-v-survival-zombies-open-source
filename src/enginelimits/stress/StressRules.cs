using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.EngineLimits.Stress
{
    /// <summary>Cuándo se deja de subir. Las reservas se comparan con las de antes de empezar.</summary>
    internal sealed class StressRules
    {
        public const float MaxP99Ms = 100f;
        private readonly HashSet<uint> _fullAtStart = new HashSet<uint>();
        private long _failuresAtStart;

        public void Baseline(LimitsSnapshot snapshot)
        {
            _fullAtStart.Clear();
            _failuresAtStart = 0;
            if (snapshot == null) return;
            foreach (var pool in snapshot.Pools)
                if (pool.Percent >= LimitsAlerts.FullPercent) _fullAtStart.Add(pool.Hash);
            _failuresAtStart = snapshot.Pools.Sum(p => (long)p.Failures);
        }

        /// <summary>Motivo para parar, o nulo si se puede seguir.</summary>
        public string Reason(LimitsSnapshot snapshot, float p99Ms, int entities, int entityLimit)
        {
            if (p99Ms > MaxP99Ms) return "frametime p99 " + (int)p99Ms + " ms";
            if (entities >= entityLimit) return "entidades " + entities + " (handles de script)";
            if (snapshot == null) return null;
            var full = snapshot.Pools.FirstOrDefault(p => p.Percent >= LimitsAlerts.FullPercent && !_fullAtStart.Contains(p.Hash));
            if (full != null) return $"reserva {full.Label} al {full.Percent}%";
            if (snapshot.Pools.Sum(p => (long)p.Failures) > _failuresAtStart) return "una reserva ha rechazado una creación";
            if (snapshot.VramBudget > 0 && snapshot.VramUsed > snapshot.VramBudget) return "VRAM por encima del presupuesto";
            return null;
        }
    }
}
