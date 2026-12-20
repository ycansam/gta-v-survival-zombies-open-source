using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Los muelles de carga de los destinos: se generan en el juego, se guardan en muelles.json y se revalidan
    /// cuando cambia lo que hay a su alrededor (cortes, decorado, coches, objetos).
    /// </summary>
    internal sealed class DockBook
    {
        private const int RefreshMs = 60000, RetryMs = 600000;
        private const float Area = 520f;

        // El número del asentamiento sale de su id (campamento12 → 12): estable en la partida, donde los ids se generan siempre igual.
        private static int SiteNumber(string id)
        {
            int digits = 0;
            foreach (char c in id) if (char.IsDigit(c)) digits = digits * 10 + (c - '0');
            return digits;
        }

        private sealed class Found
        {
            public int Route, Side;
            public List<Dock> Docks;
            public string Report;
            public Vector3 End;
            public string Sitio;
        }

        private readonly string _path, _carsPath;
        private readonly RoadGraph _graph;
        private readonly Blockades _blockades;
        private readonly Layout _layout;
        private readonly ConcurrentQueue<Found> _done = new ConcurrentQueue<Found>();
        private List<Dock> _docks = new List<Dock>();
        private List<DockSite> _sites = new List<DockSite>();
        private Dictionary<(int, int), string> _siteOf = new Dictionary<(int, int), string>();
        private List<ParkedSlot> _cars;
        private string _global = "";
        private int _seed, _next;
        private readonly Dictionary<string, int> _lastSearch = new Dictionary<string, int>();
        private volatile bool _busy;

        public DockBook(string path, string carsPath, RoadGraph graph, Blockades blockades, Layout layout)
        {
            _path = path;
            _carsPath = carsPath;
            _graph = graph;
            _blockades = blockades;
            _layout = layout;
        }

        public IReadOnlyList<Dock> All => _docks;

        /// <summary>El primer muelle libre de ese extremo de ruta (nulo si no hay).</summary>
        public Dock Pick(int route, int side, int skip = 0) =>
            _siteOf.TryGetValue((route, side), out string id)
                ? _docks.Where(d => d.sitio == id && d.estado == "ok").OrderBy(d => d.rango).Skip(skip).FirstOrDefault() : null;

        // Largo de una guía guardada: las de versiones anteriores eran más cortas y se regeneran.
        private static float LaneLength(List<Vector3> lane)
        {
            float total = 0f;
            for (int i = 1; i < lane.Count; i++) total += lane[i].DistanceTo2D(lane[i - 1]);
            return total;
        }

        // Un muelle más cerca de otro asentamiento que del suyo no es suyo.
        private string Foreign(Dock dock, DockSite own) =>
            _sites.Any(o => o != own && dock.Stop.DistanceTo2D(o.At) < System.Math.Min(dock.Stop.DistanceTo2D(own.At), o.Inner + 100f)) ? "ajeno (más cerca de otro asentamiento)" : null;

        /// <summary>Los costes de los enlaces con circular en contra del muelle muy encarecido.</summary>
        public float[] Against(Dock dock, float[] factors) => new DockFinder(_graph, factors).AgainstFlow(dock);

        public void Load(int seed)
        {
            _seed = seed;
            _lastSearch.Clear();
            // Los muelles guardados sin sitio son de la versión anterior (un muelle por extremo de ruta): se descartan y se regeneran.
            _docks = (WorldFile.Read<Dock>(_path, seed) ?? new List<Dock>()).Where(d => d.sitio != null && (d.ruta < 0 || LaneLength(d.EntryLane) >= 190f)).ToList();
            _sites = DockSites.Build(_blockades.All.ToList());
            _siteOf = _sites.SelectMany(s => s.Ends.Select(e => ((e.Route, e.Side), s.Id))).ToDictionary(p => p.Item1, p => p.Item2);
            _global = "";
            _cars = null;
            _next = 0;
        }

        public void Update()
        {
            Collect();
            if (!_graph.Ready || _busy || _seed == 0 || _blockades.Factors == null || Game.GameTime < _next) return;
            _next = Game.GameTime + RefreshMs;
            string global = $"{ObjectCatalog.Version}:{_blockades.Version}:{_layout.Pieces.Count()}";
            if (global == _global) return;
            _cars = _cars ?? WorldFile.Read<ParkedSlot>(_carsPath, _seed);
            if (_cars == null) return;
            _global = global;
            Revalidate();
        }

        // Radio del asentamiento que hay en el extremo de la ruta (los muelles quedan fuera de su corte).
        private static float Inner(Vector3 end, IReadOnlyList<Cut> cuts) =>
            cuts.Where(c => !c.paso && new Vector3(c.x, c.y, 0f).DistanceTo2D(end) < 20f).Select(c => c.r).DefaultIfEmpty(0f).Max();

        // Cada extremo con sus muelles: los que cambiaron de entorno se revalidan; si no queda ninguno libre, se buscan nuevos.
        private void Revalidate()
        {
            var clock = Stopwatch.StartNew();
            var cuts = _blockades.All.ToList();
            int same = 0, redone = 0, bad = 0;
            var jobs = new List<Action>();
            _sites = DockSites.Build(cuts);
            _siteOf = _sites.SelectMany(s => s.Ends.Select(e => ((e.Route, e.Side), s.Id))).ToDictionary(p => p.Item1, p => p.Item2);
            foreach (var site in _sites)
            {
                var own = site;
                var end = own.At;
                // Un sitio con extremo de ruta se busca con el camino de esa ruta; uno sin ruta, solo por el hueco libre más cercano.
                bool routeless = own.Ends.Count == 0;
                int r = routeless ? -1 : own.Ends[0].Route, s = routeless ? SiteNumber(own.Id) : own.Ends[0].Side;
                var previous = routeless ? end : own.Ends[0].Previous;
                var pieces = _layout.PlacedNear(end, Area).ToList();
                var cars = _cars.Where(c => new Vector3(c.x, c.y, 0f).DistanceTo2D(end) < Area).ToList();
                // Un muelle que quedó demasiado lejos de su refugio se descarta y se busca otro más cerca.
                int far = _docks.RemoveAll(d => d.sitio == own.Id && d.Stop.DistanceTo2D(end) > DockFinder.Reach(own.Inner, d.relajado) + 1f);
                if (far > 0)
                {
                    redone += far;
                    Diagnostics.StuckLog.Add(end, $"sitio {own.Id}: {far} muelles descartados por estar demasiado lejos");
                }
                var fixedCuts = cuts.Where(c => c.tipo != "aprendido").ToList();
                Func<Dock, string> check = d => Foreign(d, own) ?? DockRules.Check(d, fixedCuts, pieces, cars);
                var mine = _docks.Where(d => d.sitio == own.Id).ToList();
                foreach (var dock in mine)
                {
                    // Un muelle es fijo en la partida: una vez bueno no se invalida porque aparezca un corte aprendido o decorado nuevo.
                    if (dock.estado == "ok" && dock.omitidas != null) { same++; continue; }
                    string signature = DockSignature.Of(dock, cuts, pieces, cars);
                    // Los muelles ya guardados (también los que una versión anterior invalidó por cortes aprendidos o decorado) solo se vetan
                    // por los cortes fijos de los asentamientos; el decorado del muelle esquiva lo que haya con `omitidas`.
                    string reason = Foreign(dock, own) ?? DockRules.Check(dock, fixedCuts, pieces.Take(0).ToList(), cars.Take(0).ToList());
                    dock.estado = reason == null ? "ok" : "invalido";
                    dock.motivo = reason;
                    dock.firma = signature;
                    dock.omitidas = DockRules.Omit(dock, cuts, pieces, cars);
                    redone++;
                    if (reason != null) bad++;
                    Diagnostics.StuckLog.Add(dock.Stop, $"muelle {dock.id} firma cambiada → {dock.estado} {reason}");
                }
                if (mine.Any(d => d.estado == "ok")) continue;
                // Un sitio sin muelle no se vuelve a buscar en cada cambio: la búsqueda es cara.
                if (_lastSearch.TryGetValue(own.Id, out int last) && Game.GameTime - last < RetryMs) continue;
                _lastSearch[own.Id] = Game.GameTime;
                var finder = new DockFinder(_graph, _blockades.Factors);
                jobs.Add(() =>
                {
                    var docks = finder.Find(r, s, end, previous, own.Inner, d =>
                    {
                        d.firma = DockSignature.Of(d, cuts, pieces, cars);
                        d.omitidas = DockRules.Omit(d, cuts, pieces, cars);
                        return check(d);
                    }, out string report, routeless);
                    for (int i = 0; i < docks.Count; i++)
                    {
                        docks[i].sitio = own.Id;
                        docks[i].rango = i;
                        docks[i].id = $"{own.Id}c{i}";
                    }
                    _done.Enqueue(new Found { Route = r, Side = s, Sitio = own.Id, Docks = docks, Report = report, End = end });
                });
            }
            if (redone > 0) Save();
            foreach (var site in _sites)
            {
                var principal = Dock.Principal(_docks.Where(d => d.sitio == site.Id)).FirstOrDefault();
                Diagnostics.StuckLog.Add(site.At, principal == null ? $"sitio {site.Id} ({site.Tipo}): sin muelle todavía; extremos {site.Ends.Count}"
                    : $"sitio {site.Id} ({site.Tipo}) muelle {principal.id} a {principal.Stop.DistanceTo2D(site.At):0} m; extremos {string.Join(",", site.Ends.Select(e => $"r{e.Route}e{e.Side}"))}");
            }
            Diagnostics.StuckLog.Add(Game.Player.Character.Position, $"muelles: {_sites.Count} sitios ({_sites.Count(s => s.Parada)} paradas), {same} firmas iguales, {redone} revalidados (inválidos {bad}), {clock.ElapsedMilliseconds} ms, {jobs.Count} extremos por buscar");
            if (jobs.Count == 0) return;
            _busy = true;
            Task.Run(() =>
            {
                try
                {
                    System.Threading.Thread.CurrentThread.Priority = System.Threading.ThreadPriority.BelowNormal;
                    foreach (var job in jobs) job();
                }
                finally { _busy = false; }
            });
        }

        // Recoge lo que ha encontrado el hilo aparte.
        private void Collect()
        {
            bool any = false;
            while (_done.TryDequeue(out var found))
            {
                // Una búsqueda sin resultados no borra lo que ya había: los muelles son fijos.
                if (found.Docks.Count > 0) _docks.RemoveAll(d => d.sitio == found.Sitio);
                _docks.AddRange(found.Docks);
                any = true;
                var end = found.End;
                if (found.Docks.Count == 0) Diagnostics.StuckLog.Add(end, $"sin muelle r{found.Route}e{found.Side}: {found.Report}");
                foreach (var dock in found.Docks)
                    Diagnostics.StuckLog.Add(dock.Stop, $"muelle {dock.id} ok parada({dock.x:0},{dock.y:0}) rumbo {dock.rumbo:0} llegada {dock.llegada:0} m salida {dock.salida:0} m; {found.Report}");
            }
            if (any) Save();
        }

        private void Save()
        {
            if (_seed != 0) WorldFile.Write(_path, _seed, _docks);
        }
    }
}
