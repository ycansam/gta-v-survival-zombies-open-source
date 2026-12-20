using System;
using System.Linq;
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

        private readonly Action<string, Corridor> _onPlan;
        private readonly DockBook _docks;

        public Planner(RoadGraph graph, Blockades blockades, DockBook docks, Action<string, Corridor> onPlan)
        {
            _docks = docks;
            _onPlan = onPlan;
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
                if (points != null && points.Count >= 2)
                {
                    // Con cuerpo, la ruta empieza en el camión: nada de un primer tramo desde otro nodo.
                    if (convoy.Body != null && points[0].DistanceTo2D(convoy.At) > 3f) points.Insert(0, convoy.At);
                    // Con muelle, la ruta termina entrando recto: aproximación y parada.
                    if (convoy.PendingDock is Dock dock && !convoy.PendingDockDone)
                    {
                        // Guía por defecto: la entrada validada del muelle y luego recto hasta la parada, sin que el camión adivine.
                        var approach = new Vector3(dock.ax, dock.ay, dock.z);
                        var lane = dock.EntryLane;
                        var start = lane.Count > 1 ? lane[0] : approach;
                        while (points.Count > 2 && points[points.Count - 1].DistanceTo2D(start) < 20f) points.RemoveAt(points.Count - 1);
                        foreach (var p in lane) if (p.DistanceTo2D(approach) > 4f && p.DistanceTo2D(dock.Stop) > approach.DistanceTo2D(dock.Stop)) points.Add(p);
                        int corner = points.Count;
                        points.Add(approach);
                        Straight(points, approach, dock.Stop);
                        Round(points, corner, 24f);
                    }
                    else if (convoy.PendingExit is Dock leaving && convoy.Body != null)
                    {
                        // Salida guiada: recto hasta el punto de salida y por la guía validada; de ahí sigue la ruta calculada.
                        var leaveWay = new List<Vector3>();
                        Straight(leaveWay, leaving.Stop, new Vector3(leaving.ox, leaving.oy, leaving.z));
                        leaveWay.RemoveAt(0);
                        var leaveLane = leaving.ExitLane;
                        var leaveAt = new Vector3(leaving.ox, leaving.oy, leaving.z);
                        foreach (var p in leaveLane) if (p.DistanceTo2D(leaving.Stop) > leaveAt.DistanceTo2D(leaving.Stop)) leaveWay.Add(p);
                        var end = leaveWay[leaveWay.Count - 1];
                        while (points.Count > 2 && points[1].DistanceTo2D(end) < 15f) points.RemoveAt(1);
                        points.InsertRange(1, leaveWay);
                    }
                    convoy.PendingExit = null;
                    convoy.PendingDockDone = false;
                    LogCrossings(convoy, points);
                    Diagnostics.StuckLog.Add(convoy.At, $"[{convoy.Tag}] plan nuevo hacia {convoy.Target.X:0},{convoy.Target.Y:0}: {points.Count * 2} m, versión {convoy.PendingVersion}, tramo {convoy.Leg}");
                    var plan = new Corridor("ruta", points);
                    convoy.SetPlan(plan, convoy.PendingVersion, p => _blockades.InSite(p, 15f));
                    _onPlan(convoy.Name, plan);
                }
                else
                {
                    convoy.NextPlan = Game.GameTime + FailedMs;
                    Diagnostics.StuckLog.Add(convoy.At, $"[{convoy.Tag}] sin plan hacia {convoy.Target.X:0},{convoy.Target.Y:0} (reintento en {FailedMs / 1000} s)");
                }
                return;
            }
            if (!_graph.Ready || Game.GameTime < convoy.NextPlan) return;
            if (convoy.Plan != null && convoy.PlanVersion == _blockades.Version) return;
            if (convoy.Body != null && convoy.Plan != null && convoy.PlanVersion >= 0 && convoy.Onward == null
                && !_blockades.Touches(convoy.Plan, convoy.Progress, convoy.Progress + 1500f))
            {
                convoy.Acknowledge(_blockades.Version);
                return;
            }
            convoy.NextPlan = Game.GameTime + RetryMs;
            var factors = _blockades.Factors;
            int from = _graph.Nearest(convoy.At), to = _graph.Nearest(convoy.Target);
            Dock bay = null;
            // Solo se carga y descarga en muelles: un extremo sin muelle libre se pasa de largo.
            convoy.Dockless = convoy.AtEnd && convoy.Dock == null && _docks.Pick(convoy.RouteIndex, convoy.Extremo, convoy.DockSkip) == null;
            if (convoy.Final)
            {
                if (convoy.Dock == null && convoy.DockSkip < 4)
                {
                    convoy.Dock = _docks.Pick(convoy.RouteIndex, convoy.Extremo, convoy.DockSkip);
                    convoy.DockChecked = false;
                }
                bay = convoy.Dock;
            }
            if (bay != null)
            {
                var entry = bay.EntryLane;
                to = _graph.Nearest(entry.Count > 1 ? entry[0] : new Vector3(bay.ax, bay.ay, bay.z));
                factors = _docks.Against(bay, factors);
            }
            convoy.PendingDock = bay;
            // Un punto intermedio dentro de un campamento o base no se pisa: se va hasta la carretera de fuera.
            if (!convoy.Final)
            {
                int outside = _blockades.NodeOutside(convoy.Target);
                if (outside >= 0) to = outside;
            }
            // Con cuerpo, la ruta sale en el sentido en que mira (vuelta a la manzana, no un giro de 180°).
            bool forced = convoy.Onward != null;
            var way = convoy.Onward ?? convoy.Heading;
            if (way is Vector3 onward)
            {
                convoy.Onward = null;
                var exitDock = convoy.ExitDock;
                convoy.ExitDock = null;
                // De un muelle se sale recto hasta su punto de salida (60 m) y de ahí sigue la ruta ya comprobada, sin dar media vuelta.
                convoy.PendingExit = exitDock;
                var exitLane = exitDock?.ExitLane;
                from = exitDock != null ? _graph.Nearest(exitLane.Count > 0 ? exitLane[exitLane.Count - 1] : new Vector3(exitDock.ox, exitDock.oy, exitDock.z))
                    : forced ? _graph.Nearest(convoy.At + onward * 40f) : _graph.NearestAhead(convoy.At, onward);
                factors = factors == null ? new float[_graph.Edges] : (float[])factors.Clone();
                if (_blockades.Factors == null) for (int i = 0; i < factors.Length; i++) factors[i] = 1f;
                var origin = _graph.At(from);
                var shared = factors;
                // Nada de volver atrás cerca de donde está: se sigue de frente y se gira en el siguiente cruce.
                _graph.Within(origin.X, origin.Y, NoTurnRadius, node =>
                {
                    var here = _graph.At(node);
                    for (int e = _graph.First(node); e < _graph.Last(node); e++)
                        if (Vector3.Dot(_graph.At(_graph.Target(e)) - here, onward) < 0f) shared[e] *= NoTurnCost;
                });
            }
            convoy.PendingVersion = _blockades.Version;
            // Ya dentro de la zona de entrada del muelle: se sigue por la guía desde donde está, sin rodear 2 km para volver a entrar.
            convoy.PendingDockDone = false;
            if (bay != null && convoy.Body != null && InsideBay(convoy.At, bay))
            {
                var inside = new List<Vector3> { convoy.At };
                var approach = new Vector3(bay.ax, bay.ay, bay.z);
                bool past = Vector3.Dot(convoy.At - approach, bay.Forward) > 0f;
                var lane = bay.EntryLane;
                int near = -1;
                float best = 45f;
                for (int i = 0; i < lane.Count; i++)
                    if (lane[i].DistanceTo2D(convoy.At) < best) { best = lane[i].DistanceTo2D(convoy.At); near = i; }
                if (!past)
                {
                    for (int i = near + 1; i < lane.Count; i++)
                        if (lane[i].DistanceTo2D(approach) > 4f && lane[i].DistanceTo2D(bay.Stop) > approach.DistanceTo2D(bay.Stop)) inside.Add(lane[i]);
                    inside.Add(approach);
                }
                Straight(inside, past ? convoy.At : approach, bay.Stop);
                convoy.Pending = Task.FromResult(inside);
                convoy.PendingDockDone = true;
                return;
            }
            int seed = convoy.Name.GetHashCode() ^ (convoy.Leg * 7919) | 1;
            convoy.Pending = Task.Run(() => RouteFinder.Find(_graph, factors, from, to, seed));
        }

        // El camión ya está en la franja de entrada del muelle: a menos de 45 m de su guía o a 12 m de la huella.
        private static bool InsideBay(Vector3 at, Dock dock) => DockGeometry.Gap(dock, at.X, at.Y) < 12f || dock.EntryLane.Any(p => p.DistanceTo2D(at) < 45f);

        // Redondea el vértice v con un arco de radio ~r: el camión con remolque entra al muelle girando amplio, sin barrer el borde.
        private static void Round(List<Vector3> points, int v, float radius)
        {
            if (v < 1 || v >= points.Count - 1) return;
            var corner = points[v];
            int before = v - 1;
            while (before > 0 && points[before].DistanceTo2D(corner) < 25f) before--;
            int after = v + 1;
            while (after < points.Count - 1 && points[after].DistanceTo2D(corner) < 25f) after++;
            var d1 = corner - points[before]; d1.Z = 0f;
            var d2 = points[after] - corner; d2.Z = 0f;
            if (d1.LengthSquared() < 1f || d2.LengthSquared() < 1f) return;
            d1.Normalize(); d2.Normalize();
            float turn = (float)Math.Acos(Math.Max(-1f, Math.Min(1f, Vector3.Dot(d1, d2))));
            if (turn < 0.45f) return;
            float cut = Math.Min(radius * (float)Math.Tan(turn / 2f), 60f);
            // Lo que cae dentro del tramo recortado se sustituye por el arco.
            int from = v, to = v;
            while (from > 1 && points[from - 1].DistanceTo2D(corner) < cut) from--;
            while (to < points.Count - 2 && points[to + 1].DistanceTo2D(corner) < cut) to++;
            var start = corner - d1 * cut;
            var finish = corner + d2 * cut;
            var arc = new List<Vector3>();
            for (int i = 0; i <= 8; i++)
            {
                float s = i / 8f;
                arc.Add(start * ((1 - s) * (1 - s)) + corner * (2 * s * (1 - s)) + finish * (s * s));
            }
            points.RemoveRange(from, to - from + 1);
            points.InsertRange(from, arc);
        }

        // Puntos cada 12 m sobre una recta, de un extremo (sin repetirlo si ya está) al otro.
        private static void Straight(List<Vector3> points, Vector3 from, Vector3 to)
        {
            if (points.Count == 0 || points[points.Count - 1].DistanceTo2D(from) > 1f) points.Add(from);
            int steps = (int)(from.DistanceTo2D(to) / 12f);
            for (int i = 1; i <= steps; i++) points.Add(Vector3.Lerp(from, to, i / (float)(steps + 1)));
            points.Add(to);
        }

        // Nada de media vuelta: dar la vuelta cerca del origen cuesta tanto que el GPS prefiere cualquier otra ruta, aunque sea rodear varias manzanas.
        private const float NoTurnRadius = 160f, NoTurnCost = 1000f;

        // Si la ruta cruza un asentamiento por medio (no en su extremo), queda anotado.
        private void LogCrossings(Convoy convoy, List<Vector3> points)
        {
            var first = points[0];
            var last = points[points.Count - 1];
            foreach (var site in _blockades.Sites)
            {
                if (site.At.DistanceTo2D(first) < site.r + 20f || site.At.DistanceTo2D(last) < site.r + 20f) continue;
                int inside = 0;
                foreach (var point in points) if (site.At.DistanceTo2D(point) < site.r) inside++;
                if (inside > 0)
                    Diagnostics.StuckLog.Add(site.At, $"ruta cruza {site.tipo} {site.id}: {inside * 2} m dentro (tramo hacia {convoy.Target.X:0},{convoy.Target.Y:0})");
            }
        }

        /// <summary>Un camión no ha podido pasar: todos lo sabrán.</summary>
        public void Learn(Vector3 at) => _blockades.Learn(at);
    }
}
