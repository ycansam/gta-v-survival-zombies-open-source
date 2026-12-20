using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Math;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Busca muelles junto al extremo de una ruta: un tramo recto y sin cruces donde se entre y se salga de frente,
    /// con una llegada y una salida por el grafo sin giros en U. Puro (sin llamadas al juego): puede ir en un hilo aparte.
    /// </summary>
    internal sealed class DockFinder
    {
        /// <summary>Hasta dónde puede estar un muelle del extremo de su ruta (el refugio).</summary>
        public const float Near = 70f, FarNear = 190f;

        /// <summary>Hasta dónde llega la búsqueda desde el centro del refugio: su radio de corte más el margen del muelle (10 m) más 70 m (190 si se relaja).</summary>
        public static float Reach(float inner, bool relaxed) => inner + 10f + (relaxed ? FarNear : Near);
        private float _inner;
        private const float Approach = 70f, Exit = 60f, MaxTurn = 12f, MaxBend = 15f, Aligned = 45f, Against = 400f;
        private const int Keep = 4, Tries = 10;

        private readonly RoadGraph _graph;
        private readonly float[] _factors;

        public DockFinder(RoadGraph graph, float[] factors)
        {
            _graph = graph;
            _factors = factors;
        }

        /// <param name="check">Nulo si la huella está libre; si no, el motivo. También devuelve la firma en <see cref="Dock.firma"/>.</param>
        // Segunda pasada si la estricta no da ninguno: todos los extremos de ruta deben tener muelle, así que se admite
        // un tramo recto más corto y algo más curvo, más lejos del refugio y sin exigir que la llegada evite el giro en U.
        private bool _relaxed, _site;
        private float RMax => Reach(_inner, _relaxed);
        private float RMin => _inner + 10f;
        // La huella llega a 65 m (hasta el punto de salida); el tramo recto que se exige a la carretera sigue siendo de 50.
        private float RFront => _relaxed ? 30f : 50f;
        private float RBack => _relaxed ? 30f : DockGeometry.Back;
        private float RTurn => _relaxed ? 22f : MaxTurn;
        private float RBend => _relaxed ? 30f : MaxBend;

        public List<Dock> Find(int route, int side, Vector3 end, Vector3 previous, float inner, Func<Dock, string> check, out string report, bool site = false)
        {
            _inner = inner;
            _site = site;
            _relaxed = false;
            var docks = FindOnce(route, side, end, previous, check, out report);
            if (docks.Count > 0) return docks;
            _relaxed = true;
            docks = FindOnce(route, side, end, previous, check, out string again);
            report = $"{report}; relajado: {again}";
            foreach (var dock in docks) dock.relajado = true;
            return docks;
        }

        private List<Dock> FindOnce(int route, int side, Vector3 end, Vector3 previous, Func<Dock, string> check, out string report)
        {
            var free = new List<Dock>();
            var rejected = new Dictionary<string, int>();
            foreach (var dock in Candidates(route, side, end))
            {
                string reason = check(dock);
                if (reason == null) free.Add(dock);
                else
                {
                    string kind = reason.Split(' ')[0];
                    rejected[kind] = rejected.TryGetValue(kind, out int n) ? n + 1 : 1;
                }
            }
            int origin = _graph.Nearest(previous);
            var found = new List<Dock>();
            int tested = 0, noWay = 0;
            // Un asentamiento sin ruta de camiones no necesita llegada ni salida: basta el sitio libre más cercano.
            foreach (var dock in free.OrderBy(d => (d.Stop - end).Length()).Take(_site ? 1 : Tries))
            {
                tested++;
                if (!_site && !Routed(dock, origin)) { noWay++; continue; }
                found.Add(dock);
            }
            // El más cercano al asentamiento primero; sin repetidos (dos candidatos a menos de 5 m son el mismo sitio).
            var unique = new List<Dock>();
            foreach (var candidate in found.OrderBy(d => (d.Stop - end).Length()).ThenBy(d => d.llegada + d.salida))
                if (!unique.Any(u => u.Stop.DistanceTo2D(candidate.Stop) < 5f)) unique.Add(candidate);
            found = _site ? unique : unique.Take(Keep).ToList();
            for (int i = 0; i < found.Count; i++)
            {
                found[i].rango = i;
                found[i].id = route < 0 ? $"s{side}" : $"r{route}e{side}c{i}";
            }
            report = $"sin vetar {free.Count}, vetados {string.Join("/", rejected.Select(p => p.Key + " " + p.Value))}, con ruta {found.Count} de {tested} (sin camino o con giro en U: {noWay})";
            return found;
        }

        private IEnumerable<Dock> Candidates(int route, int side, Vector3 end)
        {
            var nodes = new List<int>();
            _graph.Within(end.X, end.Y, RMax, nodes.Add);
            foreach (int node in nodes)
            {
                var p = _graph.At(node);
                if (p.DistanceTo2D(end) < RMin || _graph.Highway(node) || _graph.Last(node) - _graph.First(node) > 2) continue;
                for (int e = _graph.First(node); e < _graph.Last(node); e++)
                {
                    var q = _graph.At(_graph.Target(e));
                    float heading = DockGeometry.Heading(p.X, p.Y, q.X, q.Y);
                    if (!Straight(node, heading, RFront) || !Straight(node, heading + 180f, RBack)) continue;
                    var dock = new Dock { ruta = route, extremo = side, x = p.X, y = p.Y, z = p.Z, rumbo = heading };
                    var forward = dock.Forward;
                    dock.ax = p.X - forward.X * Approach;
                    dock.ay = p.Y - forward.Y * Approach;
                    dock.ox = p.X + forward.X * Exit;
                    dock.oy = p.Y + forward.Y * Exit;
                    yield return dock;
                }
            }
        }

        // Sigue la carretera desde el nodo sin cruces, curvas ni autopista.
        private bool Straight(int node, float heading, float length)
        {
            float done = 0f, current = heading;
            int at = node;
            for (int step = 0; step < 24 && done < length; step++)
            {
                int best = -1;
                float turn = float.MaxValue;
                for (int e = _graph.First(at); e < _graph.Last(at); e++)
                {
                    var a = _graph.At(at);
                    var b = _graph.At(_graph.Target(e));
                    float delta = DockGeometry.Delta(DockGeometry.Heading(a.X, a.Y, b.X, b.Y), current);
                    if (delta < turn) { turn = delta; best = e; }
                }
                if (best < 0 || turn > RTurn) return false;
                int next = _graph.Target(best);
                if (_graph.Highway(next) || _graph.Last(next) - _graph.First(next) > 2) return false;
                var from = _graph.At(at);
                var to = _graph.At(next);
                current = DockGeometry.Heading(from.X, from.Y, to.X, to.Y);
                if (DockGeometry.Delta(current, heading) > RBend) return false;
                done += from.DistanceTo2D(to);
                at = next;
            }
            return done >= length;
        }

        // Llegada desde donde venía y salida de vuelta hacia allí, ambas sin giro en U y alineadas con el muelle.
        private bool Routed(Dock dock, int origin)
        {
            var factors = AgainstFlow(dock);
            var arrival = RouteFinder.Find(_graph, factors, origin, _graph.Nearest(new Vector3(dock.ax, dock.ay, dock.z)));
            var exit = RouteFinder.Find(_graph, _factors, _graph.Nearest(new Vector3(dock.ox, dock.oy, dock.z)), origin);
            if (arrival == null || exit == null || arrival.Count < 12 || exit.Count < 12) return false;
            if (!_relaxed)
            {
                if (UTurn(arrival) || UTurn(exit)) return false;
                if (DockGeometry.Delta(Heading(arrival, arrival.Count - 11, arrival.Count - 1), dock.rumbo) > Aligned) return false;
                if (DockGeometry.Delta(Heading(exit, 0, 10), dock.rumbo) > Aligned) return false;
            }
            dock.llegada = Length(arrival);
            dock.salida = Length(exit);
            dock.entrada = Flat(Tail(arrival, Guide));
            dock.salida_ruta = Flat(Tail(Enumerable.Reverse(exit).ToList(), Guide).AsEnumerable().Reverse().ToList());
            return true;
        }

        // Encarece mucho circular en contra del muelle junto a él: hay que llegar dando la vuelta por otras calles.
        public float[] AgainstFlow(Dock dock)
        {
            var factors = _factors == null ? Enumerable.Repeat(1f, _graph.Edges).ToArray() : (float[])_factors.Clone();
            _graph.Within(dock.x, dock.y, 100f, a =>
            {
                var pa = _graph.At(a);
                for (int e = _graph.First(a); e < _graph.Last(a); e++)
                {
                    var pb = _graph.At(_graph.Target(e));
                    if (DockGeometry.Gap(dock, (pa.X + pb.X) / 2f, (pa.Y + pb.Y) / 2f) > 15f) continue;
                    if (DockGeometry.Delta(DockGeometry.Heading(pa.X, pa.Y, pb.X, pb.Y), dock.rumbo) > 90f) factors[e] *= Against;
                }
            });
            return factors;
        }

        private static float Heading(List<Vector3> route, int from, int to) =>
            DockGeometry.Heading(route[from].X, route[from].Y, route[to].X, route[to].Y);

        // Los 130 m finales de un camino, como lista plana x,y,z: la guía por defecto que se guarda con el muelle.
        private const float Guide = 220f;

        private static List<Vector3> Tail(List<Vector3> route, float length)
        {
            var list = new List<Vector3>();
            float done = 0f;
            for (int i = route.Count - 1; i >= 0; i--)
            {
                list.Add(route[i]);
                if (i < route.Count - 1) done += route[i].DistanceTo2D(route[i + 1]);
                if (done >= length) break;
            }
            list.Reverse();
            return list;
        }

        private static List<float> Flat(List<Vector3> points) => points.SelectMany(p => new[] { p.X, p.Y, p.Z }).ToList();

        private static float Length(List<Vector3> route)
        {
            float total = 0f;
            for (int i = 1; i < route.Count; i++) total += route[i].DistanceTo2D(route[i - 1]);
            return total;
        }

        // Giro de más de 135° en unos 24 m.
        private static bool UTurn(List<Vector3> route)
        {
            for (int i = 6; i < route.Count - 6; i++)
            {
                var a = route[i] - route[i - 6];
                var b = route[i + 6] - route[i];
                a.Z = 0f;
                b.Z = 0f;
                if (a.LengthSquared() < 0.01f || b.LengthSquared() < 0.01f) continue;
                if (Vector3.Dot(Vector3.Normalize(a), Vector3.Normalize(b)) < -0.707f) return true;
            }
            return false;
        }
    }
}
