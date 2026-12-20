using System;
using System.Collections.Generic;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Maniobra de vuelta para camión con remolque: búsqueda de A* sobre (posición, rumbo, ángulo del remolque, marcha)
    /// con avances y retrocesos de 2,5 m. Puro: no toca el juego, solo pregunta qué celdas están ocupadas.
    /// </summary>
    internal sealed class TurnPlanner
    {
        public struct Step
        {
            public float X, Y, Theta, Psi, Steer;
            public int Dir;
        }

        /// <summary>Medidas respecto al eje trasero del camión, que es el punto que se sigue.</summary>
        public struct Body
        {
            public float Wheelbase, Front, Rear, Half, TrailerLength, TrailerHalf, KingToAxle;
        }

        private const float Stride = 2.5f, SubStep = 0.5f, MaxSteer = 0.6f, MaxArt = 1.2f;
        private const int Bins = 24, ArtBins = 9, MaxNodes = 150000;
        private static readonly float[] Steers = { -MaxSteer, -0.25f, 0f, 0.25f, MaxSteer };

        private sealed class Node
        {
            public float X, Y, Theta, Psi, Steer, Cost, Score;
            public int Dir;
            public Node Back;
        }

        private readonly Func<float, float, bool> _blocked;
        private float _along = float.NaN;
        private readonly Body _b;

        public TurnPlanner(Func<float, float, bool> blocked, Body body)
        {
            _blocked = blocked;
            _b = body;
        }

        /// <summary>Camino hasta quedar sobre la línea de salida con el rumbo pedido; nulo si no hay manera.</summary>
        public List<Step> Plan(float x, float y, float theta, float psi, float goalX, float goalY, float goalTheta, int firstDir, float along = float.NaN)
        {
            _along = along;
            var open = new Heap();
            var seen = new Dictionary<long, float>();
            var start = new Node { X = x, Y = y, Theta = theta, Psi = psi, Dir = firstDir };
            start.Score = Estimate(start, goalX, goalY, goalTheta);
            open.Push(start);
            int expanded = 0;
            while (open.Count > 0 && expanded < MaxNodes)
            {
                var node = open.Pop();
                if (Done(node, goalX, goalY, goalTheta, _along)) return Unwind(node);
                long key = Key(node);
                if (seen.TryGetValue(key, out float best) && best <= node.Cost) continue;
                seen[key] = node.Cost;
                expanded++;
                foreach (int dir in new[] { 1, -1 })
                    foreach (float steer in Steers)
                    {
                        var next = Move(node, dir, steer);
                        if (next == null) continue;
                        next.Score = next.Cost + Estimate(next, goalX, goalY, goalTheta);
                        open.Push(next);
                    }
            }
            return null;
        }

        private Node Move(Node from, int dir, float steer)
        {
            float x = from.X, y = from.Y, theta = from.Theta, psi = from.Psi;
            for (float d = 0f; d < Stride - 0.01f; d += SubStep)
            {
                float ds = dir * SubStep;
                x += (float)Math.Cos(theta) * ds;
                y += (float)Math.Sin(theta) * ds;
                float dTheta = ds * (float)Math.Tan(steer) / _b.Wheelbase;
                psi += ds / _b.KingToAxle * (float)Math.Sin(theta - psi);
                theta += dTheta;
                // Salir de un acodamiento se permite; empeorarlo pasado el límite, no.
                float art = Math.Abs(Wrap(theta - psi));
                if (art > MaxArt && art >= Math.Abs(Wrap(from.Theta - from.Psi))) return null;
                if (Hits(x, y, theta, psi)) return null;
            }
            float cost = from.Cost + Stride * (dir < 0 ? 1.7f : 1f) + (from.Dir != dir && from.Back != null ? 6f : 0f)
                + (steer != 0f ? 0.4f : 0f) + (steer != from.Steer ? 0.4f : 0f) + Math.Abs(Wrap(theta - psi)) * 0.6f;
            return new Node { X = x, Y = y, Theta = Wrap(theta), Psi = Wrap(psi), Steer = steer, Dir = dir, Cost = cost, Back = from };
        }

        // Caja del camión y caja del remolque contra las celdas ocupadas.
        private bool Hits(float x, float y, float theta, float psi)
        {
            return Box(x, y, theta, -_b.Rear, _b.Front, _b.Half) || Box(x, y, psi, -_b.TrailerLength, -0.5f, _b.TrailerHalf);
        }

        private bool Box(float x, float y, float angle, float from, float to, float half)
        {
            float c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            for (float u = from; u <= to + 0.01f; u += 1.5f)
                for (float v = -half; v <= half + 0.01f; v += half)
                    if (_blocked(x + c * u - s * v, y + s * u + c * v)) return true;
            return _blocked(x + c * to - s * 0f, y + s * to);
        }

        private static bool Done(Node n, float gx, float gy, float gTheta, float along)
        {
            // Con meta por delante: hay que haber llegado a ella, no solo a su línea.
            if (!float.IsNaN(along) && (n.X - gx) * (float)Math.Cos(gTheta) + (n.Y - gy) * (float)Math.Sin(gTheta) < along) return false;
            if (Math.Abs(Wrap(n.Theta - gTheta)) > 0.6f || Math.Abs(Wrap(n.Theta - n.Psi)) > 0.6f) return false;
            return Lateral(n.X, n.Y, gx, gy, gTheta) < 5f;
        }

        // Distancia a la línea de salida.
        private static float Lateral(float x, float y, float gx, float gy, float gTheta) =>
            Math.Abs(-(x - gx) * (float)Math.Sin(gTheta) + (y - gy) * (float)Math.Cos(gTheta));

        private float Estimate(Node n, float gx, float gy, float gTheta)
        {
            float h = Lateral(n.X, n.Y, gx, gy, gTheta) + Math.Abs(Wrap(n.Theta - gTheta)) * 6f;
            if (float.IsNaN(_along)) return h;
            float left = _along - ((n.X - gx) * (float)Math.Cos(gTheta) + (n.Y - gy) * (float)Math.Sin(gTheta));
            return h + Math.Max(0f, left);
        }

        private static long Key(Node n)
        {
            long ix = (long)Math.Floor(n.X) & 0xFFFF, iy = (long)Math.Floor(n.Y) & 0xFFFF;
            long ith = (long)Math.Round((Wrap(n.Theta) + Math.PI) / (2 * Math.PI) * Bins) % Bins;
            long ia = Math.Max(0, Math.Min(ArtBins - 1, (long)Math.Round((Wrap(n.Theta - n.Psi) + MaxArt) / (2 * MaxArt) * (ArtBins - 1))));
            return ((ix * 65536 + iy) * Bins + ith) * ArtBins * 2 + ia * 2 + (n.Dir > 0 ? 1 : 0);
        }

        private static List<Step> Unwind(Node end)
        {
            var steps = new List<Step>();
            for (var n = end; n != null && n.Back != null; n = n.Back)
                steps.Add(new Step { X = n.X, Y = n.Y, Theta = n.Theta, Psi = n.Psi, Steer = n.Steer, Dir = n.Dir });
            steps.Reverse();
            return steps;
        }

        public static float Wrap(float a)
        {
            while (a > Math.PI) a -= 2f * (float)Math.PI;
            while (a < -Math.PI) a += 2f * (float)Math.PI;
            return a;
        }

        private sealed class Heap
        {
            private readonly List<Node> _items = new List<Node>();
            public int Count => _items.Count;

            public void Push(Node n)
            {
                _items.Add(n);
                int i = _items.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (_items[p].Score <= _items[i].Score) break;
                    (_items[p], _items[i]) = (_items[i], _items[p]);
                    i = p;
                }
            }

            public Node Pop()
            {
                var top = _items[0];
                var last = _items[_items.Count - 1];
                _items.RemoveAt(_items.Count - 1);
                if (_items.Count == 0) return top;
                _items[0] = last;
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, m = i;
                    if (l < _items.Count && _items[l].Score < _items[m].Score) m = l;
                    if (r < _items.Count && _items[r].Score < _items[m].Score) m = r;
                    if (m == i) break;
                    (_items[m], _items[i]) = (_items[i], _items[m]);
                    i = m;
                }
                return top;
            }
        }
    }
}
