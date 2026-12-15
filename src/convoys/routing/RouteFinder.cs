using System;
using System.Collections.Generic;
using GTA.Math;

namespace UltimoRefugio.Convoys
{
    /// <summary>A* sobre la red de carreteras. Se puede llamar desde un hilo aparte: no toca el juego.</summary>
    internal static class RouteFinder
    {
        private const int MaxExpansions = 90000;
        private const float Spacing = 25f;

        /// <param name="factor">Multiplicador por enlace (1 libre); nulo, todos libres.</param>
        /// <returns>Puntos de la ruta; nulo si no hay camino.</returns>
        public static List<Vector3> Find(RoadGraph graph, float[] factor, int from, int to)
        {
            if (from < 0 || to < 0) return null;
            int n = graph.Nodes;
            var cost = new float[n];
            var before = new int[n];
            for (int i = 0; i < n; i++)
            {
                cost[i] = float.MaxValue;
                before[i] = -1;
            }
            var goal = graph.At(to);
            var open = new Heap();
            cost[from] = 0f;
            open.Push(Estimate(graph, from, goal), from);
            int expanded = 0;
            while (open.Count > 0 && expanded++ < MaxExpansions)
            {
                open.Pop(out float priority, out int node);
                if (node == to) return Path(graph, before, to);
                if (priority > cost[node] + Estimate(graph, node, goal) + 0.01f) continue;
                for (int e = graph.First(node); e < graph.Last(node); e++)
                {
                    int next = graph.Target(e);
                    float through = cost[node] + graph.Cost(e) * (factor == null ? 1f : factor[e]);
                    if (through >= cost[next]) continue;
                    cost[next] = through;
                    before[next] = node;
                    open.Push(through + Estimate(graph, next, goal), next);
                }
            }
            return null;
        }

        // Nunca más que el camino real: la mejor carretera cuesta 0,8 por metro.
        private static float Estimate(RoadGraph graph, int node, Vector3 goal) =>
            graph.At(node).DistanceTo2D(goal) * 0.8f;

        private static List<Vector3> Path(RoadGraph graph, int[] before, int end)
        {
            var nodes = new List<int>();
            for (int at = end; at >= 0; at = before[at]) nodes.Add(at);
            nodes.Reverse();
            var points = new List<Vector3>();
            foreach (int node in nodes)
            {
                var p = graph.At(node);
                // Un punto cada pocos metros basta para seguir la carretera.
                if (points.Count == 0 || p.DistanceTo2D(points[points.Count - 1]) >= Spacing) points.Add(p);
            }
            var last = graph.At(end);
            if (points.Count == 1 || points[points.Count - 1] != last) points.Add(last);
            return points;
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
