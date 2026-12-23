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
        /// <summary>Con la lejanía se pone una de cada n piezas: el detalle baja con la distancia.</summary>
        public bool Thin;
        /// <summary>Piezas vivas que el tope global MaxProps le guarda a esta capa (0 = ninguna).</summary>
        public int Reserve;
        /// <summary>Sus celdas se crean antes que las de las demás capas.</summary>
        public bool First;
    }

    /// <summary>Crea y borra el decorado por celdas con un presupuesto por fotograma.</summary>
    internal sealed class DecorStreamer
    {
        private const int SweepMs = 500, RetryMs = 400, MaxTries = 30;
        private const float FarFrom = 200f, SparseFrom = 120f, ThinFrom = 250f, ThinEvery = 120f;
        /// <summary>
        /// Se crea algo más allá de la distancia de dibujo (CreateMargin): la pieza ya existe, invisible, cuando el jugador se acerca
        /// y entra sola por el LOD, sin chocar con Spawn.InFace (90 m). Se retira pasado HideMargin: entre ambos no hay vaivén.
        /// </summary>
        private const float CreateMargin = 30f, HideMargin = 60f;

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
            /// <summary>Piezas planificadas al crear la celda.</summary>
            public int Planned;
            public readonly List<Prop> Props = new List<Prop>();
            /// <summary>El sitio de cada pieza viva (mismo índice que Props): si se aleja más allá de su dibujo, vuelve a Todo.</summary>
            public readonly List<DecorSpot> Spots = new List<DecorSpot>();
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
        private readonly GroundAudit _audit = new GroundAudit();
        private int _nextSweep, _creates = DecorSettings.CreatesPerFrame;
        private bool _blocked;
        private int _reserve;
        private double _avg, _worst;

        public DecorStreamer(PropPlacer placer, Func<Vector3, bool> allowed)
        {
            _placer = placer;
            _allowed = allowed;
        }

        public void Add(DecorSource source) => _sources.Add(source);

        private Func<string, bool> _taken;

        /// <summary>Lo que el jugador aparta del decorado pasa a recordarse y su sitio no lo vuelve a crear.</summary>
        public void Remember(Func<Prop, string, bool> adopt, Func<string, bool> taken)
        {
            _taken = taken;
            _mobiles.Pushed = (prop, id) =>
            {
                if (!adopt(prop, id)) return false;
                // Deja de ser de su celda: descargarla ya no lo borra.
                foreach (var cell in _cells.Values)
                {
                    int i = cell.Props.FindIndex(p => p.Handle == prop.Handle);
                    if (i < 0) continue;
                    cell.Kinds[(int)cell.Spots[i].Kind]--;
                    cell.Props.RemoveAt(i);
                    cell.Spots.RemoveAt(i);
                    break;
                }
                return true;
            };
        }

        private static string IdOf(DecorSpot spot) => string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "decor:{0:0.0};{1:0.0}", spot.X, spot.Y);

        public int Live => _cells.Values.Sum(c => c.Props.Count);

        public int LiveBy(char kind) => _cells.Values.Where(c => c.Source.Kind == kind).Sum(c => c.Props.Count);

        public int Mobiles => _mobiles.Count;

        public int Settled => _settle.Settled;
        public int Regrounded => _audit.Fixed;

        public int SettlePending => _settle.Pending;

        /// <summary>Piezas vivas de ese tipo, de cualquier capa.</summary>
        public int LiveKind(DecorKind kind) => _cells.Values.Sum(c => c.Kinds[(int)kind]);

        public int LiveKindBy(char source, DecorKind kind) => _cells.Values.Where(c => c.Source.Kind == source).Sum(c => c.Kinds[(int)kind]);


        /// <summary>Piezas de la capa que aún se pueden crear al ponerse a la vista.</summary>
        public int Reserved => _reserve;

        /// <summary>Celdas de la capa con algo planificado a menos de range del punto: (total, sin ninguna pieza viva).</summary>
        public (int Total, int Empty) CellsNear(char kind, Vector3 at, float range)
        {
            var near = _cells.Values.Where(c => c.Source.Kind == kind && c.Planned > 0 && c.Center.DistanceTo2D(at) < range).ToList();
            return (near.Count, near.Count(c => c.Props.Count == 0));
        }

        /// <summary>Piezas por crear de la capa que ya se ven, sin contar coches.</summary>
        public int PendingVisible(char kind, Vector3 player, Vector3 focus) =>
            _cells.Values.Where(c => c.Source.Kind == kind)
                .Sum(c => c.Todo.Count(t => t.Spot.Kind != DecorKind.Wreck && Visible(t.Spot, player, focus, CreateMargin)));

        public double AvgMs => _avg;

        public double WorstMs => _worst;

        public void ResetWorst() => _worst = 0;

        public void Update(Ped player)
        {
            _watch.Restart();
            var focus = Outlook.Focus(player);
            int now = Game.GameTime;
            if (now >= _nextSweep) Sweep(player.Position, focus, now);
            Ceiling();
            _mobiles.Update(player.Position, now);
            _settle.Update(player.Position, now);
            _audit.Update(player.Position, now);
            Delete();
            if (!_blocked)
            {
                PlanOne(focus);
                Create(player.Position, focus, now);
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
            _audit.Clear();
        }

        private static int _killFrame, _killCount;

        private static void Kill(Prop p)
        {
            // Un solo paso por fotograma, con el nombre del primero y la cuenta: no satura el anillo.
            if (_killFrame != Game.FrameCount)
            {
                _killFrame = Game.FrameCount;
                _killCount = 0;
                string name = "?";
                try { if (p != null && p.Exists()) name = p.Model.Hash.ToString(); } catch (Exception) { }
                UltimoRefugio.Diagnostics.Breadcrumb.Step("borrar decorado " + name);
            }
            _killCount++;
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
                if (!far && cell.Source.Enabled())
                {
                    Hide(cell, player, focus);
                    continue;
                }
                foreach (var p in cell.Props) _doomed.Enqueue(p);
                _cells.Remove(key);
            }
            Reserve(player, focus);
        }

        // La capa con reserva (caos) cuenta lo que le falta por poner; si el tope global no le deja sitio, se retira pradera y flora lejanas.
        private void Reserve(Vector3 player, Vector3 focus)
        {
            var source = _sources.FirstOrDefault(s => s.Reserve > 0);
            if (source == null) return;
            int own = 0, pend = 0;
            if (source.Enabled())
                foreach (var cell in _cells.Values.Where(c => c.Source == source))
                {
                    own += cell.Props.Count;
                    pend += cell.Todo.Count(t => t.Spot.Kind != DecorKind.Wreck && Visible(t.Spot, player, focus, CreateMargin));
                }
            _reserve = Math.Min(source.Reserve, own + pend);
            int over = Live - (DecorSettings.MaxProps - Math.Max(0, _reserve - own));
            if (over <= 0) return;
            int left = Math.Min(over, DecorSettings.EvictPerSweep);
            foreach (char kind in new[] { 'm', 'f' })
            {
                var far = new List<(Cell Cell, int Index, float Distance)>();
                foreach (var cell in _cells.Values.Where(c => c.Source.Kind == kind))
                    for (int i = 0; i < cell.Spots.Count; i++)
                    {
                        var at = new Vector3(cell.Spots[i].X, cell.Spots[i].Y, 0f);
                        if (at.DistanceTo2D(player) > 90f) far.Add((cell, i, at.DistanceTo2D(focus)));
                    }
                var chosen = far.OrderByDescending(f => f.Distance).Take(left).ToList();
                foreach (var group in chosen.GroupBy(f => f.Cell))
                    foreach (var f in group.OrderByDescending(f => f.Index)) Retire(f.Cell, f.Index);
                left -= chosen.Count;
                if (left <= 0) return;
            }
        }

        // Lo que ya no se dibuja (pasado su LOD y el margen) se borra y vuelve a la cola: el tope sigue al jugador y no lo gastan piezas invisibles.
        private void Hide(Cell cell, Vector3 player, Vector3 focus)
        {
            for (int i = cell.Props.Count - 1; i >= 0; i--)
            {
                if (Visible(cell.Spots[i], player, focus, HideMargin)) continue;
                Retire(cell, i);
            }
        }

        // Quita la pieza viva i: se borra y su sitio vuelve a la cola.
        private void Retire(Cell cell, int i)
        {
            var spot = cell.Spots[i];
            _doomed.Enqueue(cell.Props[i]);
            cell.Props.RemoveAt(i);
            cell.Spots.RemoveAt(i);
            cell.Kinds[(int)spot.Kind]--;
            cell.Todo.Add(new Pending { Spot = spot });
        }

        private static bool Visible(DecorSpot spot, Vector3 player, Vector3 focus, float margin)
        {
            var at = new Vector3(spot.X, spot.Y, 0f);
            float reach = DecorSettings.Lod(spot.Kind) + margin;
            return at.DistanceTo2D(player) <= reach || at.DistanceTo2D(focus) <= reach;
        }

        private void Delete()
        {
            for (int i = 0; i < DecorSettings.DeletesPerFrame && _doomed.Count > 0; i++) Kill(_doomed.Dequeue());
        }

        // Cada fotograma (la cuenta del mundo se renueva cada 400 ms y suma lo que se crea entretanto): nunca se pasa del techo.
        private void Ceiling()
        {
            bool over = UltimoRefugio.Spawning.PropBudget.Count >= DecorSettings.DecorCeiling;
            if (over && !_blocked) StuckLog.Trace("decor: techo de props del mundo alcanzado, sin crear mas");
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
                    // Lejos solo se ponen algunas piezas (una de cada 1 a 6): el árbol cercano es denso y el lejano, un punto en el horizonte.
                    int step = !source.Thin ? 1 : System.Math.Max(1, 1 + (int)((cell.Center.DistanceTo2D(focus) - ThinFrom) / ThinEvery));
                    foreach (var s in spots.Where((s, i) => i % step == 0 && _allowed(new Vector3(s.X, s.Y, 0f))).Take(source.Cap))
                        cell.Todo.Add(new Pending { Spot = s });
                    cell.Planned = cell.Todo.Count;
                    _cells[(source.Kind, c.X, c.Y)] = cell;
                    return;
                }
            }
        }

        private void Create(Vector3 player, Vector3 focus, int now)
        {
            var ready = _cells.Values.Where(c => c.Todo.Count > 0).OrderBy(c => c.Source.First ? 0 : 1).ThenBy(c => c.Center.DistanceTo2D(focus)).ToList();
            if (ready.Count == 0) return;
            int live = Live, attempts = 0, probes = 0, farLeft = Math.Max(1, _creates / 4);
            var capLive = new Dictionary<char, int>();
            foreach (var s in _sources.Where(s => s.LiveCap > 0))
                capLive[s.Kind] = _cells.Values.Where(c => c.Source == s).Sum(c => s.CapKind == null ? c.Props.Count : c.Kinds[(int)s.CapKind.Value]);
            var reserved = _sources.FirstOrDefault(s => s.Reserve > 0);
            int chaosLive = reserved == null ? 0 : _cells.Values.Where(c => c.Source == reserved).Sum(c => c.Props.Count);
            foreach (var cell in ready)
            {
                var src = cell.Source;
                // Las demás capas no pueden gastar el hueco que el tope global le guarda al caos.
                if (src != reserved && live >= DecorSettings.MaxProps - Math.Max(0, _reserve - chaosLive)) continue;
                bool distant = cell.Center.DistanceTo2D(focus) > FarFrom;
                for (int i = 0; i < cell.Todo.Count;)
                {
                    if (attempts >= _creates || _watch.Elapsed.TotalMilliseconds >= DecorSettings.BudgetMs) return;
                    if (live >= DecorSettings.MaxProps || probes >= DecorSettings.ProbesPerFrame) return;
                    if (src != reserved && live >= DecorSettings.MaxProps - Math.Max(0, _reserve - chaosLive)) break;
                    if (distant && farLeft <= 0) break;
                    var item = cell.Todo[i];
                    if (_taken != null && _taken(IdOf(item.Spot))) { cell.Todo.RemoveAt(i); continue; }
                    bool capped = src.LiveCap > 0 && (src.CapKind == null || item.Spot.Kind == src.CapKind.Value);
                    bool hidden = item.Spot.Sparse && new Vector3(item.Spot.X, item.Spot.Y, 0f).DistanceTo2D(focus) > SparseFrom
                        || !Visible(item.Spot, player, focus, CreateMargin);
                    if (item.Next > now || hidden || capped && capLive[src.Kind] >= src.LiveCap) { i++; continue; }
                    if (item.Spot.Kind == DecorKind.Wreck && new Vector3(item.Spot.X, item.Spot.Y, 0f).DistanceTo2D(player) > DecorSettings.WreckOffer) { i++; continue; }
                    attempts++;
                    probes++;
                    if (distant) farLeft--;
                    var prop = _placer.TryCreate(item.Spot, out bool retry, out bool wait, out bool mobile, out var settling);
                    if (prop != null)
                    {
                        UltimoRefugio.Spawning.PropBudget.Added();
                        cell.Props.Add(prop);
                        cell.Spots.Add(item.Spot);
                        cell.Kinds[(int)item.Spot.Kind]++;
                        if (mobile) _mobiles.Add(prop, IdOf(item.Spot));
                        if (settling != null && settling.Far) _settle.Add(prop, settling);
                        if (settling != null && settling.Soft) _audit.Add(prop, settling);
                        if (capped) capLive[src.Kind]++;
                        if (src == reserved) chaosLive++;
                        live++;
                        cell.Todo.RemoveAt(i);
                        if (UltimoRefugio.Spawning.PropBudget.Count >= DecorSettings.DecorCeiling) { _blocked = true; return; }
                        continue;
                    }
                    else if (retry && wait)
                    {
                        // Esperar no es intentar: devuelve el cupo del fotograma.
                        attempts--;
                        if (distant) farLeft++;
                        item.Next = now + DecorSettings.WaitMs;
                        i++;
                        continue;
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
