using System;
using System.Collections.Generic;
using GTA.Math;

namespace UltimoRefugio.Convoys
{
    /// <summary>A* sobre la red de carreteras. Se puede llamar desde un hilo aparte: no toca el juego.</summary>
    internal static class RouteFinder
    {
        private const int MaxExpansions = 300000;
        private const float Spacing = 2f;

        /// <param name="factor">Multiplicador por enlace (1 libre); nulo, todos libres.</param>
        /// <returns>Puntos de la ruta; nulo si no hay camino.</returns>
        /// <remarks>
        /// El estado es el enlace por el que se llega (no el nodo), para poder castigar los giros: un giro de unos 90° cuesta
        /// como cientos de metros extra, así que el camino prefiere dar un rodeo largo y recto a un atajo con varios giros seguidos.
        /// </remarks>
        public static List<Vector3> Find(RoadGraph graph, float[] factor, int from, int to, int seed = 0)
        {
            if (from < 0 || to < 0) return null;
            int edges = graph.Edges;
            var source = new int[edges];
            for (int n = 0; n < graph.Nodes; n++)
                for (int e = graph.First(n); e < graph.Last(n); e++) source[e] = n;
            var cost = new float[edges];
            var before = new int[edges];
            for (int i = 0; i < edges; i++)
            {
                cost[i] = float.MaxValue;
                before[i] = -1;
            }
            var goal = graph.At(to);
            var open = new Heap();
            for (int e = graph.First(from); e < graph.Last(from); e++)
            {
                cost[e] = Step(graph, factor, from, e, seed);
                open.Push(cost[e] + Estimate(graph, graph.Target(e), goal), e);
            }
            int expanded = 0, end = -1;
            while (open.Count > 0 && expanded++ < MaxExpansions)
            {
                open.Pop(out float priority, out int arrived);
                int node = graph.Target(arrived);
                if (node == to) { end = arrived; break; }
                if (priority > cost[arrived] + Estimate(graph, node, goal) + 0.01f) continue;
                var heading = graph.At(node) - graph.At(source[arrived]);
                for (int e = graph.First(node); e < graph.Last(node); e++)
                {
                    float through = cost[arrived] + Step(graph, factor, node, e, seed) + TurnPenalty(heading, graph.At(graph.Target(e)) - graph.At(node));
                    if (through >= cost[e]) continue;
                    cost[e] = through;
                    before[e] = arrived;
                    open.Push(through + Estimate(graph, graph.Target(e), goal), e);
                }
            }
            if (end < 0) return null;
            var nodes = new List<int>();
            for (int e = end; e >= 0; e = before[e]) nodes.Add(graph.Target(e));
            nodes.Add(from);
            nodes.Reverse();
            return Path(graph, nodes);
        }

        private static float Step(RoadGraph graph, float[] factor, int node, int edge, int seed) =>
            graph.Cost(edge) * (factor == null ? 1f : factor[edge]) * Variety(graph, node, graph.Target(edge), seed);

        // Desde 55° de giro cada grado cuesta; a 90° son unos 170 m extra y media vuelta unos 390 m.
        private const float TurnFrom = 55f, TurnBase = 80f, TurnPerDegree = 2.5f;

        private static float TurnPenalty(Vector3 heading, Vector3 next)
        {
            heading.Z = 0f;
            next.Z = 0f;
            float a = heading.Length(), b = next.Length();
            if (a < 1f || b < 1f) return 0f;
            float cos = Math.Max(-1f, Math.Min(1f, Vector3.Dot(heading, next) / (a * b)));
            float angle = (float)(Math.Acos(cos) * 180.0 / Math.PI);
            return angle <= TurnFrom ? 0f : TurnBase + (angle - TurnFrom) * TurnPerDegree;
        }

        // Cada camión ve las carreteras algo distintas (hasta +40 % por zona de 400 m): no van todos por la misma.
        // Nunca abarata, así que la estimación sigue siendo válida.
        private static float Variety(RoadGraph graph, int a, int b, int seed)
        {
            if (seed == 0) return 1f;
            var mid = (graph.At(a) + graph.At(b)) * 0.5f;
            int h = ((int)Math.Floor(mid.X / 400f) * 73856093) ^ ((int)Math.Floor(mid.Y / 400f) * 19349663) ^ (seed * 83492791);
            return 1f + 0.4f * ((h & 0xFFFF) / 65535f);
        }

        // Nunca más que el camino real: la mejor carretera cuesta 1 por metro.
        private static float Estimate(RoadGraph graph, int node, Vector3 goal) =>
            graph.At(node).DistanceTo2D(goal);

        private static List<Vector3> Path(RoadGraph graph, List<int> nodes)
        {
            int end = nodes[nodes.Count - 1];
            var points = new List<Vector3>();
            foreach (int node in nodes)
            {
                var p = graph.At(node);
                // Un punto cada pocos metros basta para seguir la carretera.
                if (points.Count == 0 || p.DistanceTo2D(points[points.Count - 1]) >= Spacing) points.Add(p);
            }
            var last = graph.At(end);
            if (points.Count == 1 || points[points.Count - 1] != last) points.Add(last);
            return RouteSmooth.Apply(points);
        }

        private sealed class Heap
        {
            private readonly List<(float Priority, int Node)> _items = new List<(float, int)>();

            public int Count => _items.Count;

            public void Push(float priority, int node)
            {
                _items.Add((priority, node));
                int i = _items.Count - 1;
                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (_items[parent].Priority <= _items[i].Priority) break;
                    (_items[parent], _items[i]) = (_items[i], _items[parent]);
                    i = parent;
                }
            }

            public void Pop(out float priority, out int node)
            {
                priority = _items[0].Priority;
                node = _items[0].Node;
                int last = _items.Count - 1;
                _items[0] = _items[last];
                _items.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, small = i;
                    if (l < _items.Count && _items[l].Priority < _items[small].Priority) small = l;
                    if (r < _items.Count && _items[r].Priority < _items[small].Priority) small = r;
                    if (small == i) break;
                    (_items[small], _items[i]) = (_items[i], _items[small]);
                    i = small;
                }
            }
        }
    }
}
