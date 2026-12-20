using System;
using System.Collections.Generic;
using GTA.Math;
using UltimoRefugio.Convoys;

namespace UltimoRefugio.Scenario
{
    internal enum RoadKind { None, Track, Paved, Highway }

    /// <summary>Qué carretera cruza cada cuadro de 60 m del mapa, según la red de carreteras.</summary>
    internal sealed class RoadCover
    {
        private const float Cell = 60f, Step = 20f;

        private readonly RoadGraph _graph;
        private Dictionary<(int X, int Y), RoadKind> _cells;

        public RoadCover(RoadGraph graph) => _graph = graph;

        /// <summary>La red se lee en segundo plano; hasta entonces no se puede preguntar.</summary>
        public bool Pending => !_graph.Ready && !_graph.Failed;

        public RoadKind At(Vector3 position)
        {
            if (!_graph.Ready) return RoadKind.None;
            if (_cells == null) _cells = Build();
            return _cells.TryGetValue(Of(position.X, position.Y), out var kind) ? kind : RoadKind.None;
        }

        /// <summary>Si hay carretera o camino a menos de esa distancia.</summary>
        public bool Near(Vector3 position, float radius)
        {
            if (!_graph.Ready) return true;
            bool found = false;
            _graph.Within(position.X, position.Y, radius, node => found = true);
            return found;
        }

        private static (int X, int Y) Of(float x, float y) => ((int)Math.Floor(x / Cell), (int)Math.Floor(y / Cell));

        // Se recorre cada tramo, no solo sus extremos: en autopista los nodos van muy separados.
        private Dictionary<(int X, int Y), RoadKind> Build()
        {
            var cells = new Dictionary<(int X, int Y), RoadKind>();
            for (int node = 0; node < _graph.Nodes; node++)
                for (int edge = _graph.First(node); edge < _graph.Last(node); edge++)
                {
                    int next = _graph.Target(edge);
                    var kind = _graph.Track(node) || _graph.Track(next) ? RoadKind.Track
                        : _graph.Highway(node) && _graph.Highway(next) ? RoadKind.Highway : RoadKind.Paved;
                    Vector3 from = _graph.At(node), to = _graph.At(next);
                    int steps = 1 + (int)(from.DistanceTo2D(to) / Step);
                    for (int i = 0; i <= steps; i++)
                    {
                        float t = i / (float)steps;
                        var cell = Of(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t);
                        if (!cells.TryGetValue(cell, out var old) || old < kind) cells[cell] = kind;
                    }
                }
            return cells;
        }
    }
}
