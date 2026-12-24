using System;
using System.Collections.Generic;

namespace UltimoRefugio.Lighting
{
    /// <summary>
    /// Reparte el presupuesto de luces: las más cercanas y, del resto, una por celda para que la lejanía no quede a oscuras.
    /// En cada celda gana la de menor identificador, que no cambia de una selección a otra.
    /// </summary>
    internal sealed class LightSplit<T>
    {
        private readonly Dictionary<long, int> _index = new Dictionary<long, int>();
        private readonly List<T> _cells = new List<T>();

        public int Near { get; private set; }
        public int Far { get; private set; }

        /// <param name="sorted">Candidatas de cerca a lejos.</param>
        public void Select(List<T> sorted, List<T> chosen, int near, int far, float cell, Func<T, float> x, Func<T, float> y, Func<T, uint> id)
        {
            chosen.Clear();
            Near = Math.Min(near, sorted.Count);
            for (int i = 0; i < Near; i++) chosen.Add(sorted[i]);
            Far = 0;
            if (far <= 0) return;
            _index.Clear();
            _cells.Clear();
            for (int i = Near; i < sorted.Count; i++)
            {
                T lamp = sorted[i];
                long key = ((long)(int)Math.Floor(x(lamp) / cell) << 32) ^ (uint)(int)Math.Floor(y(lamp) / cell);
                if (!_index.TryGetValue(key, out int at)) { _index[key] = _cells.Count; _cells.Add(lamp); }
                else if (id(lamp) < id(_cells[at])) _cells[at] = lamp;
            }
            Far = Math.Min(far, _cells.Count);
            for (int i = 0; i < Far; i++) chosen.Add(_cells[i]);
        }
    }
}
