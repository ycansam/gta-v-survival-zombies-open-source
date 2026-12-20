using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Convoys
{
    /// <summary>Un tramo de carretera cortado o lento, tal como se escribe en cortes.json.</summary>
    internal sealed class Cut
    {
        public string id { get; set; }
        public string tipo { get; set; }
        public float x { get; set; }
        public float y { get; set; }
        public float r { get; set; }
        /// <summary>Hay un carril libre: se pasa, pero despacio.</summary>
        public bool paso { get; set; }

        internal Vector3 At => new Vector3(x, y, 0f);
    }

    /// <summary>
    /// Todo lo que corta carreteras, conocido de antemano y a kilómetros: sitios fijos del mod, lo que
    /// hay apuntado en decorado.json y lo que los camiones han ido aprendiendo. Da el coste de cada enlace.
    /// </summary>
    internal sealed class Blockades
    {
        private const float Slow = 4f, Closed = 50f, Forbidden = 400f, Control = 150f, SceneMeters = 300f, PieceMeters = 60f, WreckMeters = 40f, CarMeters = 20f, MinEdge = 30f, Learned = 15f;
        private const int RefreshMs = 60000, MaxLearned = 200;

        private readonly string _path, _carsPath;
        private readonly Layout _layout;
        private readonly RoadGraph _graph;
        private readonly List<Cut> _learned = new List<Cut>();
        private List<Cut> _all = new List<Cut>();
        private int _seed, _next;
        private List<ParkedSlot> _cars;
        private string _signature = "";
        private bool _busy;
        private volatile float[] _factors;
        private volatile int _version;

        public Blockades(string path, string carsPath, Layout layout, RoadGraph graph)
        {
            _path = path;
            _carsPath = carsPath;
            _layout = layout;
            _graph = graph;
        }

        /// <summary>Sube cada vez que cambia el mapa de cortes.</summary>
        public int Version => _version;

        public float[] Factors => _factors;

        public IReadOnlyList<Cut> All => _all;

        /// <summary>Refugios, campamentos, bases y fortalezas: por medio de ellos un transporte no pasa.</summary>
        public IEnumerable<Cut> Sites => _all.Where(c => Settlements.Contains(c.tipo) || c.tipo == "control");

        /// <summary>El punto cae dentro de un asentamiento o control (con ese margen).</summary>
        public bool InSite(Vector3 point, float margin) => Sites.Any(c => c.At.DistanceTo2D(point) < c.r + margin);

        /// <summary>
        /// Si el punto cae dentro de un asentamiento (o a menos de <paramref name="margin"/>), el nodo de carretera más
        /// próximo que queda fuera; si no, -1.
        /// </summary>
        public int NodeOutside(Vector3 point, float margin = 30f)
        {
            var sites = Sites.ToList();
            if (!sites.Any(c => c.At.DistanceTo2D(point) < c.r + margin)) return -1;
            int best = -1;
            float distance = float.MaxValue;
            _graph.Within(point.X, point.Y, 500f, node =>
            {
                var at = _graph.At(node);
                if (sites.Any(c => c.At.DistanceTo2D(at) < c.r + margin)) return;
                float d = at.DistanceTo2D(point);
                if (d < distance)
                {
                    distance = d;
                    best = node;
                }
            });
            return best;
        }

        public void Load(int seed)
        {
            _seed = seed;
            _learned.Clear();
            _learned.AddRange((WorldFile.Read<Cut>(_path, seed) ?? new List<Cut>()).Where(c => c.tipo == "aprendido"));
            _signature = "";
            _cars = null;
            _next = 0;
        }

        /// <summary>
        /// Cuánto avanza de verdad un camión sin cuerpo en este punto (1 = libre): lo que tiene un cuerpo real que frenar,
        /// rodear o apartar le cuesta tiempo también cuando nadie lo ve. Cortes, zonas pasables y objetos fijos cercanos.
        /// </summary>
        public float SpeedScale(Vector3 at)
        {
            float factor = 1f;
            // Dentro de un asentamiento no se frena: de ahí salen los transportes, y esos cortes solo encarecen la ruta.
            if (_all.Any(c => Settlements.Contains(c.tipo) && c.At.DistanceTo2D(at) < c.r)) return 1f;
            foreach (var cut in _all)
                if (cut.At.DistanceTo2D(at) < cut.r) factor = Math.Max(factor, cut.paso ? Slow : Closed);
            int fixedNear = 0;
            foreach (var piece in _layout.PlacedNear(at, 15f).Take(40))
            {
                var info = Memory.ObjectCatalog.Get(piece.modelo);
                if (info == null || info.movil != "si") fixedNear++;
            }
            return 1f / Math.Min(factor + fixedNear * 0.5f, 8f);
        }

        /// <summary>¿Algún corte cerrado queda sobre la ruta en ese tramo? Si no, no hace falta recalcular.</summary>
        public bool Touches(UltimoRefugio.Scenario.Corridor plan, float from, float to)
        {
            foreach (var cut in _all)
            {
                if (cut.paso) continue;
                plan.Along(cut.At, from, to, out float lateral);
                if (lateral < cut.r + 10f) return true;
            }
            return false;
        }

        /// <summary>Un camión no ha podido pasar por aquí.</summary>
        public void Learn(Vector3 at)
        {
            // Contra lo que se ha atascado: ese modelo cuenta como fijo.
            foreach (var piece in _layout.PlacedNear(at, 12f).Take(6)) Memory.ObjectCatalog.Blocked(piece.modelo);
            // Atascado dentro de una zona «pasable»: no lo es. Se cierra entera, no solo el punto donde se paró.
            float r = Learned;
            foreach (var cut in _all)
                if (cut.paso && cut.At.DistanceTo2D(at) < cut.r + Learned) r = Math.Max(r, cut.r);
            if (_learned.Count >= MaxLearned || _learned.Any(c => c.At.DistanceTo2D(at) < Learned && c.r >= r)) return;
            _learned.Add(new Cut { id = $"aprendido{_learned.Count}", tipo = "aprendido", x = at.X, y = at.Y, r = r });
            _next = 0;
        }

        /// <summary>Se revisa de vez en cuando; el cálculo pesado va a un hilo aparte.</summary>
        public void Update()
        {
            if (!_graph.Ready || _busy || Game.GameTime < _next) return;
            _next = Game.GameTime + RefreshMs;
            var cuts = Derive().Concat(_learned).ToList();
            var pieces = _layout.PlacedOutside("ruin").Select(p =>
            {
                Memory.ObjectCatalog.Weigh(p.modelo, PieceMeters, 7f, out float meters, out float reach);
                return new PieceWeight { X = p.x, Y = p.y, Meters = meters, Reach = reach };
            }).ToList();
            var scenes = _layout.Centers("ruin").ToList();
            string signature = Memory.ObjectCatalog.Version + ":" + pieces.Count + "/" + scenes.Count + (_cars != null ? "c" : "-")
                + string.Join("|", cuts.Select(c => $"{c.tipo}{(int)c.x},{(int)c.y},{(int)c.r}{c.paso}"));
            if (signature == _signature) return;
            _signature = signature;
            _all = cuts;
            if (_seed != 0) WorldFile.Write(_path, _seed, cuts);
            _busy = true;
            Task.Run(() =>
            {
                try
                {
                    _factors = Compute(cuts, pieces, scenes);
                    _version++;
                }
                finally
                {
                    _busy = false;
                }
            });
        }

        private static readonly HashSet<string> Settlements = new HashSet<string> { "base", "campamento", "fortaleza", "muralla", "refugio", "refugiados" };

        private struct PieceWeight { public float X, Y, Meters, Reach; }

        private float[] Compute(List<Cut> cuts, List<PieceWeight> pieces, List<Vector3> scenes)
        {
            // Cada obstáculo cuesta metros de rodeo al tramo donde está: una escena de ruinas (coches destrozados
            // sobre la calzada) mucho más que un coche aparcado.
            if (_cars == null && _seed != 0) _cars = WorldFile.Read<ParkedSlot>(_carsPath, _seed);
            var weight = new float[_graph.Edges];
            if (_cars != null)
                foreach (var car in _cars) Weigh(weight, car.x, car.y, car.estado == "roto" ? WreckMeters : CarMeters, 7f);
            foreach (var piece in pieces) Weigh(weight, piece.X, piece.Y, piece.Meters, piece.Reach);
            foreach (var scene in scenes) Weigh(weight, scene.X, scene.Y, SceneMeters, 14f);
            var node = new float[_graph.Nodes];
            for (int i = 0; i < node.Length; i++) node[i] = 1f;
            foreach (var cut in cuts)
            {
                // Por medio de un refugio, base o campamento no se pasa: solo si no hay ninguna otra forma de llegar.
                // Un control militar con carril libre sigue siendo un cuello de botella: solo si no hay otra carretera.
                float factor = Settlements.Contains(cut.tipo) ? Forbidden : cut.tipo == "control" ? Control : cut.paso ? Slow : Closed;
                _graph.Within(cut.x, cut.y, cut.r, i => node[i] = Math.Max(node[i], factor));
            }
            var edge = new float[_graph.Edges];
            for (int a = 0; a < node.Length; a++)
                for (int e = _graph.First(a); e < _graph.Last(a); e++)
                {
                    float length = Math.Max(MinEdge, _graph.At(a).DistanceTo2D(_graph.At(_graph.Target(e))));
                    edge[e] = Math.Max(Math.Max(node[a], node[_graph.Target(e)]), Math.Min(Closed, 1f + weight[e] / length));
                }
            return edge;
        }

        // Suma metros de rodeo a los tramos de carretera que pasan cerca del punto.
        private void Weigh(float[] weight, float x, float y, float meters, float reach)
        {
            _graph.Within(x, y, 70f, a =>
            {
                var pa = _graph.At(a);
                for (int e = _graph.First(a); e < _graph.Last(a); e++)
                {
                    var pb = _graph.At(_graph.Target(e));
                    if (SegmentDistance(x, y, pa, pb) < reach) weight[e] += meters;
                }
            });
        }

        private static float SegmentDistance(float x, float y, Vector3 a, Vector3 b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, length = dx * dx + dy * dy;
            float t = length < 0.01f ? 0f : Math.Max(0f, Math.Min(1f, ((x - a.X) * dx + (y - a.Y) * dy) / length));
            float px = a.X + dx * t - x, py = a.Y + dy * t - y;
            return (float)Math.Sqrt(px * px + py * py);
        }

        private IEnumerable<Cut> Derive()
        {
            int n = 0;
            foreach (var p in WorldSettings.Hotspots.Concat(WorldSettings.Roadblocks))
                yield return Make("corte", p, 40f, true, n++);
            foreach (var o in OutpostSettings.All)
                yield return o.Checkpoint ? Make("control", o.Position, 40f, true, n++)
                    : Make(o.Military ? "base" : "campamento", o.Position, o.Military ? 50f : 45f, false, n++);
            foreach (var p in JamSettings.Sites) yield return Make("cola", p, 120f, true, n++);
            foreach (var s in StrongholdSettings.All) yield return Make("fortaleza", s.Center, 70f, false, n++);
            // El refugio propio y el campamento de refugiados que hay junto a cada base.
            if (SafeZones.Home is Vector3 home) yield return Make("refugio", home, SurvivalSettings.RefugeRadius + 25f, false, n++);
            foreach (var o in OutpostSettings.All.Where(o => o.Military && !o.Checkpoint))
                yield return Make("refugiados", o.Position + new Vector3(OutpostSettings.RefugeesDistance, 0f, 0f), 55f, false, n++);
            // Lo realmente construido, apuntado en decorado.json.
            foreach (var p in _layout.Spots("muralla")) yield return Make("muralla", p, 30f, false, n++);
            foreach (var p in _layout.Spots("road")) yield return Make("corte", p, 40f, true, n++);
            foreach (var p in _layout.Spots("jam")) yield return Make("cola", p, 120f, true, n++);
        }

        private static Cut Make(string kind, Vector3 at, float radius, bool pass, int n) =>
            new Cut { id = kind + n, tipo = kind, x = at.X, y = at.Y, r = radius, paso = pass };
    }
}
