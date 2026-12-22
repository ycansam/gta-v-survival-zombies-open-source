using System;
using System.Collections.Generic;
using UltimoRefugio.Convoys;

namespace UltimoRefugio.Decor
{
    internal struct SegFrame
    {
        public int Lo, Hi;
        public float Dist, Z, Along, Lateral;
        /// <summary>Dirección unitaria del tramo (de a a b).</summary>
        public float Dx, Dy;
        public bool Highway, Track;
    }

    /// <summary>Distancia de un punto a la carretera más cercana, medida contra los segmentos de la red.</summary>
    internal sealed class RoadClearance
    {
        private const float Search = 40f;

        private readonly RoadGraph _graph;

        public RoadClearance(RoadGraph graph) => _graph = graph;

        public bool Ready => _graph.Ready;

        /// <summary>
        /// Falso si la red aún no está cargada (la celda espera). Sin carretera a menos de 40 m, distance es 999 y roadZ es NaN.
        /// </summary>
        public bool Measure(float x, float y, out float distance, out float roadZ, out bool highway) =>
            Measure(x, y, out distance, out roadZ, out highway, out _);

        /// <summary>Como Measure; track indica que el tramo más cercano es pista o camino lateral.</summary>
        public bool Measure(float x, float y, out float distance, out float roadZ, out bool highway, out bool track)
        {
            track = false;
            distance = 999f;
            roadZ = float.NaN;
            highway = false;
            if (!_graph.Ready) return false;
            float best = float.MaxValue, bestZ = float.NaN;
            bool bestHighway = false, bestTrack = false;
            _graph.Within(x, y, Search, node =>
            {
                var a = _graph.At(node);
                for (int e = _graph.First(node); e < _graph.Last(node); e++)
                {
                    int to = _graph.Target(e);
                    var b = _graph.At(to);
                    float dx = b.X - a.X, dy = b.Y - a.Y, length = dx * dx + dy * dy;
                    float t = length < 0.0001f ? 0f : Math.Max(0f, Math.Min(1f, ((x - a.X) * dx + (y - a.Y) * dy) / length));
                    float px = a.X + dx * t - x, py = a.Y + dy * t - y, d = px * px + py * py;
                    if (d >= best) continue;
                    best = d;
                    bestZ = a.Z + (b.Z - a.Z) * t;
                    bestHighway = _graph.HighwayLike(node) || _graph.HighwayLike(to);
                    bestTrack = _graph.Track(node) || _graph.Track(to);
                }
            });
            if (best == float.MaxValue) return true;
            distance = (float)Math.Sqrt(best);
            roadZ = bestZ;
            highway = bestHighway;
            track = bestTrack;
            return true;
        }

        /// <summary>Todos los tramos a menos de reach de (x, y), con su posición lateral y longitudinal (clave común a ambos sentidos).</summary>
        public void Frames(float x, float y, float reach, List<SegFrame> into)
        {
            into.Clear();
            if (!_graph.Ready) return;
            _graph.Within(x, y, Search, node =>
            {
                var a = _graph.At(node);
                for (int e = _graph.First(node); e < _graph.Last(node); e++)
                {
                    int to = _graph.Target(e);
                    var b = _graph.At(to);
                    float dx = b.X - a.X, dy = b.Y - a.Y, length = dx * dx + dy * dy;
                    float t = length < 0.0001f ? 0f : Math.Max(0f, Math.Min(1f, ((x - a.X) * dx + (y - a.Y) * dy) / length));
                    float px = a.X + dx * t - x, py = a.Y + dy * t - y, dist = (float)Math.Sqrt(px * px + py * py);
                    if (dist >= reach) continue;
                    bool forward = node < to;
                    float cross = dx * (y - a.Y) - dy * (x - a.X);
                    float side = (cross >= 0f ? 1f : -1f) * (forward ? 1f : -1f);
                    float len = (float)Math.Sqrt(length);
                    into.Add(new SegFrame
                    {
                        Lo = Math.Min(node, to), Hi = Math.Max(node, to), Dist = dist, Z = a.Z + (b.Z - a.Z) * t,
                        Along = forward ? t * len : (1f - t) * len, Lateral = side * dist,
                        Dx = len > 0.001f ? dx / len : 1f, Dy = len > 0.001f ? dy / len : 0f,
                        Highway = _graph.HighwayLike(node) || _graph.HighwayLike(to), Track = _graph.Track(node) || _graph.Track(to),
                    });
                }
            });
        }

        /// <summary>Mitad del ancho de la calzada: 6 m en calle, 12 en autopista.</summary>
        public static float Half(bool highway) => highway ? 12f : 6f;
    }
}
