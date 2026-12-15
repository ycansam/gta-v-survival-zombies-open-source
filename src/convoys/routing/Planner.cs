using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GTA;
using GTA.Math;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    /// <summary>El GPS propio: da a cada transporte la mejor ruta por carretera hasta su siguiente punto.</summary>
    internal sealed class Planner
    {
        private const int RetryMs = 20000, FailedMs = 30000;

        private readonly RoadGraph _graph;
        private readonly Blockades _blockades;

        public Planner(RoadGraph graph, Blockades blockades)
        {
            _graph = graph;
            _blockades = blockades;
        }

        public RoadGraph Graph => _graph;
        public Blockades Blockades => _blockades;

        public void Update(Convoy convoy)
        {
            if (convoy.Pending != null)
            {
                if (!convoy.Pending.IsCompleted) return;
                var points = convoy.Pending.Status == TaskStatus.RanToCompletion ? convoy.Pending.Result : null;
                convoy.Pending = null;
                if (points != null && points.Count >= 2) convoy.SetPlan(new Corridor("ruta", points), convoy.PendingVersion);
                else convoy.NextPlan = Game.GameTime + FailedMs;
                return;
            }
            if (!_graph.Ready || Game.GameTime < convoy.NextPlan) return;
            if (convoy.Plan != null && convoy.PlanVersion == _blockades.Version) return;
            convoy.NextPlan = Game.GameTime + RetryMs;
            var factors = _blockades.Factors;
            int from = _graph.Nearest(convoy.At), to = _graph.Nearest(convoy.Target);
            convoy.PendingVersion = _blockades.Version;
            convoy.Pending = Task.Run(() => RouteFinder.Find(_graph, factors, from, to));
        }

        /// <summary>Un camión no ha podido pasar: todos lo sabrán.</summary>
        public void Learn(Vector3 at) => _blockades.Learn(at);
    }
}
