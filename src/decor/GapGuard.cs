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
        private const float Section = 4f, Need = 3.5f, Window = 4.5f;

        private readonly Dictionary<(int, int, int), List<float[]>> _used = new Dictionary<(int, int, int), List<float[]>>();
        private readonly List<SegFrame> _frames = new List<SegFrame>();
        private readonly RoadClearance _road;

        public GapGuard(RoadClearance road) => _road = road;

        /// <summary>Coloca una pieza con colisión de ese radio si no cierra el último hueco; z es la altura de la calle.</summary>
        public bool TryAdd(float x, float y, float radius, out float z)
        {
            z = float.NaN;
            float reach = radius + Window;
            _road.Frames(x, y, reach, _frames);
            float nearest = float.MaxValue;
            foreach (var f in _frames)
            {
                if ((f.Highway || f.Track) && f.Dist < RoadClearance.Half(false) + radius) return false;
                if (f.Highway || f.Track || f.Dist >= nearest) continue;
                nearest = f.Dist;
                z = f.Z;
            }
            if (nearest > 7f) return false;
            var pending = new List<((int, int, int) Key, float Lo, float Hi)>();
            foreach (var f in _frames)
            {
                if (f.Dist >= reach) continue;
                int from = (int)Math.Floor((f.Along - radius) / Section) - 1, to = (int)Math.Floor((f.Along + radius) / Section) + 1;
                for (int i = from; i <= to; i++)
                {
                    var key = (f.Lo, f.Hi, i);
                    _used.TryGetValue(key, out var list);
                    if (!HasGap(list, f.Lateral - radius, f.Lateral + radius))
                    {
                        DebrisStats.GapDiscards++;
                        return false;
                    }
                    pending.Add((key, f.Lateral - radius, f.Lateral + radius));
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

        private static bool HasGap(List<float[]> list, float lo, float hi)
        {
            var all = new List<float[]>(list ?? new List<float[]>()) { new[] { lo, hi } };
            all.Sort((a, b) => a[0].CompareTo(b[0]));
            float cursor = -Window;
            foreach (var iv in all)
            {
                if (iv[1] <= -Window || iv[0] >= Window) continue;
                if (iv[0] - cursor >= Need) return true;
                cursor = Math.Max(cursor, iv[1]);
            }
            return Window - cursor >= Need;
        }
    }
}
