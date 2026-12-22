using System;
using System.Collections.Generic;

namespace UltimoRefugio.Decor
{
    /// <summary>
    /// Garantiza por sección transversal (4 m de calzada) un hueco libre de colisión de 3,5 m como mínimo.
    /// El hueco puede estar a la izquierda, al centro o a la derecha y cambiar de una sección a otra.
    /// </summary>
    internal sealed class GapGuard
    {
        private const float Section = 4f;

        private readonly Dictionary<(int, int, int), List<float[]>> _used = new Dictionary<(int, int, int), List<float[]>>();
        private readonly List<SegFrame> _frames = new List<SegFrame>();
        private readonly RoadClearance _road;

        private readonly bool _highway;
        private readonly float _need, _window;

        /// <summary>Con highway, vigila la calzada de autopista (hueco de 4 m en 12,5 m a cada lado); sin él, la de calles normales.</summary>
        public GapGuard(RoadClearance road, bool highway = false)
        {
            _road = road;
            _highway = highway;
            _need = highway ? 4f : 3.5f;
            _window = highway ? 12.5f : 4.5f;
        }

        /// <summary>Coloca una pieza con colisión de ese radio si no cierra el último hueco; z es la altura de la calle.</summary>
        public bool TryAdd(float x, float y, float radius, out float z) => TryAdd(x, y, radius, radius, out z);

        /// <summary>Como TryAdd con la media huella a lo largo de la calzada y a lo ancho por separado.</summary>
        public bool TryAdd(float x, float y, float alongRadius, float lateralRadius, out float z)
        {
            z = float.NaN;
            float radius = Math.Max(alongRadius, lateralRadius);
            float reach = radius + _window;
            _road.Frames(x, y, reach, _frames);
            float nearest = float.MaxValue;
            foreach (var f in _frames)
            {
                if (_highway)
                {
                    if (!f.Highway || f.Track || f.Dist >= nearest) continue;
                }
                else
                {
                    if ((f.Highway || f.Track) && f.Dist < RoadClearance.Half(false) + radius) return false;
                    if (f.Highway || f.Track || f.Dist >= nearest) continue;
                }
                nearest = f.Dist;
                z = f.Z;
            }
            if (nearest > (_highway ? RoadClearance.Half(true) + 1f : 7f)) return false;
            var pending = new List<((int, int, int) Key, float Lo, float Hi)>();
            foreach (var f in _frames)
            {
                if (f.Dist >= reach || _highway && !f.Highway) continue;
                int from = (int)Math.Floor((f.Along - alongRadius) / Section) - 1, to = (int)Math.Floor((f.Along + alongRadius) / Section) + 1;
                for (int i = from; i <= to; i++)
                {
                    var key = (f.Lo, f.Hi, i);
                    _used.TryGetValue(key, out var list);
                    if (!HasGap(list, f.Lateral - lateralRadius, f.Lateral + lateralRadius))
                    {
                        DebrisStats.GapDiscards++;
                        return false;
                    }
                    pending.Add((key, f.Lateral - lateralRadius, f.Lateral + lateralRadius));
                }
            }
            foreach (var p in pending) Remember(p.Key, p.Lo, p.Hi);
            return true;
        }

        private void Remember((int, int, int) key, float lo, float hi)
        {
            if (!_used.TryGetValue(key, out var list)) _used[key] = list = new List<float[]>();
            list.Add(new[] { lo, hi });
        }

        private bool HasGap(List<float[]> list, float lo, float hi)
        {
            var all = new List<float[]>(list ?? new List<float[]>()) { new[] { lo, hi } };
            all.Sort((a, b) => a[0].CompareTo(b[0]));
            float cursor = -_window;
            foreach (var iv in all)
            {
                if (iv[1] <= -_window || iv[0] >= _window) continue;
                if (iv[0] - cursor >= _need) return true;
                cursor = Math.Max(cursor, iv[1]);
            }
            return _window - cursor >= _need;
        }
    }
}
