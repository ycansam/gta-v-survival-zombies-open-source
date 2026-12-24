using System;
using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.EngineLimits.Stress
{
    /// <summary>Tiempos de fotograma de una ventana: media, percentiles y peor.</summary>
    internal sealed class FrameStats
    {
        private readonly List<float> _ms = new List<float>();

        public int Count => _ms.Count;
        public void Add(float ms) => _ms.Add(ms);
        public void Reset() => _ms.Clear();

        public float Mean => _ms.Count == 0 ? 0f : _ms.Average();
        public float Max => _ms.Count == 0 ? 0f : _ms.Max();

        public float Percentile(int percent)
        {
            if (_ms.Count == 0) return 0f;
            var sorted = _ms.OrderBy(v => v).ToList();
            int rank = (int)Math.Ceiling(percent / 100.0 * sorted.Count);
            return sorted[Math.Max(0, Math.Min(sorted.Count - 1, rank - 1))];
        }
    }
}
