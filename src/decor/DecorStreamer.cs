using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Decor
{
    /// <summary>Una capa del decorado: de dónde salen sus celdas y cómo se planifican.</summary>
    internal sealed class DecorSource
    {
        public char Kind;
        public int Cap;
        public Func<bool> Enabled;
        public Func<Vector3, IEnumerable<(int X, int Y)>> Near;
        public Func<int, int, Vector3> Center;
        /// <summary>Nulo = aún no se puede planificar; vacío = nada que poner.</summary>
        public Func<int, int, List<DecorSpot>> Plan;
        /// <summary>Distancia a la que se descarga la capa (0 = la general).</summary>
        public float Forget;
        /// <summary>Tope de piezas vivas de esta capa (0 = sin tope); cuenta solo CapKind si se indica.</summary>
        public int LiveCap;
        public DecorKind? CapKind;
        /// <summary>No cuenta para MaxProps.</summary>
        public bool Exempt;
    }

    /// <summary>Crea y borra el decorado por celdas con un presupuesto por fotograma.</summary>
    internal sealed class DecorStreamer
    {
        private const int SweepMs = 500, CeilingMs = 2000, RetryMs = 400, MaxTries = 30;
        private const float FarFrom = 200f, SparseFrom = 120f;

        private sealed class Pending
        {
            public DecorSpot Spot;
            public int Next, Tries;
        }

        private sealed class Cell
        {
            public DecorSource Source;
            public Vector3 Center;
            public readonly List<Pending> Todo = new List<Pending>();
            public readonly List<Prop> Props = new List<Prop>();
            public readonly int[] Kinds = new int[Enum.GetValues(typeof(DecorKind)).Length];
        }

        private readonly PropPlacer _placer;
        private readonly Func<Vector3, bool> _allowed;
        private readonly List<DecorSource> _sources = new List<DecorSource>();
        private readonly Dictionary<(char, int, int), Cell> _cells = new Dictionary<(char, int, int), Cell>();
        private readonly MobileProps _mobiles = new MobileProps();
        private readonly Queue<Prop> _doomed = new Queue<Prop>();
        private readonly Stopwatch _watch = new Stopwatch();
        private readonly SettleQueue _settle = new SettleQueue();
        private int _nextSweep, _nextCeiling, _creates = DecorSettings.CreatesPerFrame;
        private bool _blocked;
        private double _avg, _worst;

        public DecorStreamer(PropPlacer placer, Func<Vector3, bool> allowed)
        {
            _placer = placer;
            _allowed = allowed;
        }

        public void Add(DecorSource source) => _sources.Add(source);

        public int Live => _cells.Values.Sum(c => c.Props.Count);

        public int LiveBy(char kind) => _cells.Values.Where(c => c.Source.Kind == kind).Sum(c => c.Props.Count);

        public int Mobiles => _mobiles.Count;

        public int Settled => _settle.Settled;

        public int SettlePending => _settle.Pending;

        /// <summary>Piezas vivas de ese tipo, de cualquier capa.</summary>
        public int LiveKind(DecorKind kind) => _cells.Values.Sum(c => c.Kinds[(int)kind]);

        public int LiveKindBy(char source, DecorKind kind) => _cells.Values.Where(c => c.Source.Kind == source).Sum(c => c.Kinds[(int)kind]);

        private int LiveCounted => _cells.Values.Where(c => !c.Source.Exempt).Sum(c => c.Props.Count);

        public double AvgMs => _avg;

        public double WorstMs => _worst;

        public void ResetWorst() => _worst = 0;

        public void Update(Ped player)
        {
            _watch.Restart();
            var focus = Outlook.Focus(player);
            int now = Game.GameTime;
            if (now >= _nextSweep) Sweep(player.Position, focus, now);
            if (now >= _nextCeiling) Ceiling(now);
            _mobiles.Update(player.Position, now);
            _settle.Update(player.Position, now);
            Delete();
            if (!_blocked)
            {
                PlanOne(focus);
                Create(focus, now);
            }
            double ms = _watch.Elapsed.TotalMilliseconds;
            _avg += (ms - _avg) * 0.05;
            if (ms > _worst) _worst = ms;
        }

        /// <summary>Borra todo de golpe (al descartar la partida).</summary>
        public void Clear()
        {
            foreach (var cell in _cells.Values) foreach (var p in cell.Props) Kill(p);
            while (_doomed.Count > 0) Kill(_doomed.Dequeue());
            _cells.Clear();
            _settle.Clear();
        }

        private static void Kill(Prop p)
        {
            if (p != null && p.Exists()) p.Delete();
        }

        // Cada 500 ms: lo lejano y lo de capas apagadas pasa a la cola de borrado.
        private void Sweep(Vector3 player, Vector3 focus, int now)
        {
            _nextSweep = now + SweepMs;
            // Autolimitación: si el decorado cuesta más de 2 ms de media, se crean menos piezas por fotograma.
            _creates = _avg > 2.0 ? Math.Max(2, _creates - 1) : _avg < 1.2 ? Math.Min(DecorSettings.CreatesPerFrame, _creates + 1) : _creates;
            foreach (var key in _cells.Keys.ToList())
            {
                var cell = _cells[key];
                float forget = cell.Source.Forget > 0f ? cell.Source.Forget : DecorSettings.Forget;
                bool far = cell.Center.DistanceTo2D(player) > forget && cell.Center.DistanceTo2D(focus) > forget;
                if (!far && cell.Source.Enabled()) continue;
                foreach (var p in cell.Props) _doomed.Enqueue(p);
                _cells.Remove(key);
            }
        }

        private void Delete()
        {
            for (int i = 0; i < DecorSettings.DeletesPerFrame && _doomed.Count > 0; i++) Kill(_doomed.Dequeue());
        }

        private void Ceiling(int now)
        {
            _nextCeiling = now + CeilingMs;
            bool over = World.GetAllProps().Length > DecorSettings.WorldPropCeiling;
            if (over && !_blocked) StuckLog.Trace("decor: techo de props del mundo superado, sin crear mas");
            _blocked = over;
        }

        private void PlanOne(Vector3 focus)
        {
            foreach (var source in _sources.Where(s => s.Enabled()))
            {
                var best = source.Near(focus).Where(c => !_cells.ContainsKey((source.Kind, c.X, c.Y)))
                    .OrderBy(c => source.Center(c.X, c.Y).DistanceTo2D(focus)).ToList();
                foreach (var c in best)
                {
                    var spots = source.Plan(c.X, c.Y);
                    if (spots == null) break;
                    var cell = new Cell { Source = source, Center = source.Center(c.X, c.Y) };
                    foreach (var s in spots.Where(s => _allowed(new Vector3(s.X, s.Y, 0f))).Take(source.Cap))
                        cell.Todo.Add(new Pending { Spot = s });
                    _cells[(source.Kind, c.X, c.Y)] = cell;
                    return;
                }
            }
        }

        private void Create(Vector3 focus, int now)
        {
            var ready = _cells.Values.Where(c => c.Todo.Count > 0).OrderBy(c => c.Center.DistanceTo2D(focus)).ToList();
            if (ready.Count == 0) return;
            int live = LiveCounted, attempts = 0, farLeft = Math.Max(1, _creates / 4);
            var capLive = new Dictionary<char, int>();
            foreach (var s in _sources.Where(s => s.LiveCap > 0))
                capLive[s.Kind] = _cells.Values.Where(c => c.Source == s).Sum(c => s.CapKind == null ? c.Props.Count : c.Kinds[(int)s.CapKind.Value]);
            foreach (var cell in ready)
            {
                var src = cell.Source;
                bool distant = cell.Center.DistanceTo2D(focus) > FarFrom;
                for (int i = 0; i < cell.Todo.Count;)
                {
                    if (attempts >= _creates || _watch.Elapsed.TotalMilliseconds >= DecorSettings.BudgetMs) return;
                    if (!src.Exempt && live >= DecorSettings.MaxProps) break;
                    if (distant && farLeft <= 0) break;
                    var item = cell.Todo[i];
                    bool capped = src.LiveCap > 0 && (src.CapKind == null || item.Spot.Kind == src.CapKind.Value);
                    bool hidden = item.Spot.Sparse && new Vector3(item.Spot.X, item.Spot.Y, 0f).DistanceTo2D(focus) > SparseFrom;
                    if (item.Next > now || hidden || capped && capLive[src.Kind] >= src.LiveCap) { i++; continue; }
                    attempts++;
                    if (distant) farLeft--;
                    var prop = _placer.TryCreate(item.Spot, out bool retry, out bool mobile, out var settling);
                    if (prop != null)
                    {
                        cell.Props.Add(prop);
                        cell.Kinds[(int)item.Spot.Kind]++;
                        if (mobile) _mobiles.Add(prop);
                        if (settling != null) _settle.Add(prop, settling);
                        if (capped) capLive[src.Kind]++;
                        if (!src.Exempt) live++;
                    }
                    else if (retry && ++item.Tries < MaxTries)
                    {
                        item.Next = now + RetryMs;
                        i++;
                        continue;
                    }
                    cell.Todo.RemoveAt(i);
                }
            }
        }
    }
}
