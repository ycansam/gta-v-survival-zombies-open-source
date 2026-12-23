using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Convoys
{
    /// <summary>Todos los transportes del mapa: avanzan, toman cuerpo cerca y se reponen.</summary>
    internal sealed partial class Traffic
    {
        private static readonly float[] Shifts = { 0f, 20f, -20f, 40f, -40f, 60f, -60f, 90f, -90f, 130f, -130f };
        private readonly List<Convoy> _convoys = new List<Convoy>();
        private readonly List<int> _replace = new List<int>();
        private readonly RoadSense _roads;
        private int _last, _turn;
        private readonly Deliveries _deliveries = new Deliveries();

        private readonly Corridors _corridors;
        private readonly Planner _planner;
        private readonly Occupancy _occupancy;

        public Traffic(RoadSense roads, Corridors corridors, Planner planner, Occupancy occupancy)
        {
            _occupancy = occupancy;
            _planner = planner;
            _corridors = corridors;
            _roads = roads;
            for (int i = 0; i < ConvoySettings.Count; i++) _convoys.Add(Make(i));
        }

        public IReadOnlyList<Convoy> All => _convoys;

        /// <summary>Dónde están los que tienen cuerpo.</summary>
        /// <summary>Artilleros de escolta disparando: los infectados van también a por ellos.</summary>
        public IEnumerable<Ped> Gunners => _convoys.Select(c => c.Body?.Gunner).Where(p => p != null);

        public IEnumerable<Ped> Soldiers => _convoys.Where(c => c.Body != null).SelectMany(c => c.Body.Soldiers);

        public IEnumerable<Vector3> Bodies => _convoys.Where(c => c.Body != null).Select(c => c.At);

        public void Update(Ped player, IReadOnlyList<Ped> threats, RelationshipGroup group)
        {
            float seconds = _last == 0 ? 0f : Math.Min(2000, Game.GameTime - _last) / 1000f;
            _last = Game.GameTime;
            _deliveries.Update(_convoys);
            foreach (var convoy in _convoys.ToList())
            {
                _planner.Update(convoy);
                React(convoy, convoy.Tick());
                if (convoy.Body == null) Travel(convoy, player, group, seconds);
                else Run(convoy, player, threats);
            }
            foreach (int due in _replace.Where(t => Game.GameTime >= t).ToList())
            {
                _replace.Remove(due);
                _convoys.Add(Make(Spawn.Next(0, ConvoySettings.Routes.Length)));
            }
        }

        /// <summary>Lo que se mueve a mano, en cada fotograma.</summary>
        public void Frame()
        {
            Loosen.Update(Game.Player.Character.Position);
            foreach (var convoy in _convoys)
                if (convoy.Body != null && !convoy.Body.Destroyed) convoy.Body.Frame();
        }

        /// <summary>Conducción de los que tienen cuerpo; va en el tick rápido.</summary>
        private int _traceAt;

        public void Drive()
        {
            // Rayos de este tick: los cuerpos se turnan para que ninguno se quede sin ver.
            Probe.Budget = 700;
            var bodies = _convoys.Where(c => c.Body != null).ToList();
            if (bodies.Count == 0) return;
            _occupancy.Refresh(bodies.Select(b => b.At).ToList());
            for (int i = 0; i < bodies.Count; i++)
            {
                var convoy = bodies[(i + _turn) % bodies.Count];
                convoy.Body.Cap = convoy.ApproachCap;
                convoy.Body.Steer(convoy.Aim, convoy.Plan, convoy.PlanVersion, convoy.End);
                if (Game.GameTime >= _traceAt)
                    Diagnostics.StuckLog.Trace($"{convoy.Name} ({convoy.At.X:0},{convoy.At.Y:0}) {convoy.Body.Trace} prog={convoy.Progress:0}/{convoy.End:0} parado={convoy.Stopped} muelle={(convoy.Dock != null ? convoy.Dock.id : "-")} paraen={convoy.StopRemaining:0}");
            }
            if (Game.GameTime >= _traceAt) _traceAt = Game.GameTime + 1000;
            _turn++;
        }

        public void Clear()
        {
            _roads.Restore();
            foreach (var convoy in _convoys)
            {
                convoy.Body?.Delete();
                convoy.Body = null;
            }
        }

        // Al acabar una fase, lo que se ve cambia con ella.
        private static void React(Convoy convoy, Convoy.Change change)
        {
            var body = convoy.Body;
            if (change != Convoy.Change.None) Diagnostics.StuckLog.Add(convoy.At, $"[{convoy.Tag}] {(change == Convoy.Change.Unloaded ? "descargado, empieza a cargar" : "cargado, sale")} (cuerpo {(body != null ? "sí" : "no")})");
            if (change == Convoy.Change.Unloaded) body?.Unload();
            else if (change == Convoy.Change.Left)
            {
                body?.Reload();
                body?.Release();
            }
        }

        /// <summary>Comercio con uno parado y cerca; verdadero si ha atendido la tecla.</summary>
        public bool Use(Ped player, Camps.TradeMenu trade)
        {
            foreach (var convoy in _convoys)
            {
                if (convoy.Body == null || !convoy.Stopped || convoy.Body.Position.DistanceTo2D(player.Position) > 9f) continue;
                if (convoy.Cargo.Stall is Camps.Stall stall && convoy.Stock > 0)
                    trade.OpenTruck(stall, player.Position, "Camión: " + convoy.Cargo.Name, () => convoy.Stock,
                        () => convoy.Stock--, () => convoy.Stopped && convoy.Body != null);
                else UltimoRefugio.Ui.Notices.Info(convoy.Cargo.Stall == null ? "Llevan gente, no mercancía." : "Ya no le queda nada que vender.");
                return true;
            }
            return false;
        }

        private static Convoy Make(int route) => new Convoy(
            ConvoySettings.Routes[route % ConvoySettings.Routes.Length],
            ConvoySettings.Cargos[Spawn.Next(0, ConvoySettings.Cargos.Length)]);

        private void Travel(Convoy convoy, Ped player, RelationshipGroup group, float seconds)
        {
            if (convoy.Restored != null) { PutBack(convoy, player, group); return; }
            if (convoy.Wrecked) return;
            // Con el GPS listo, sin ruta no avanza campo a través: espera su ruta.
            if (Game.GameTime >= convoy.ScaleAt)
            {
                convoy.ScaleAt = Game.GameTime + 500;
                convoy.VirtualScale = _planner.Blockades.SpeedScale(convoy.At);
            }
            if (!convoy.Queued && (convoy.Plan != null || !_planner.Graph.Ready)) convoy.Advance(ConvoySettings.VirtualSpeed * convoy.VirtualScale * seconds);
            if (convoy.At.DistanceTo2D(player.Position) > ConvoySettings.ShowAt) return;
            if (!Place(convoy, player, out var road, out var heading)) return;
            convoy.Body = ConvoyBody.Create(convoy.Cargo, road, heading, group, _corridors, _occupancy);
            if (convoy.Body != null)
            {
                convoy.Body.Tag = convoy.Tag;
                Diagnostics.StuckLog.Add(road, $"[{convoy.Tag}] aparece: {convoy.Cargo.Name}, tramo {convoy.Leg}, plan {convoy.Plan.Length:0} m, progreso {convoy.Progress:0}, a {road.DistanceTo2D(player.Position):0} m del jugador, {(Scenario.Night.Is ? "noche" : "día")}");
            }
            convoy.QueueHeld = false;
            convoy.Waiting = convoy.Body == null ? "cargando modelos" : null;
            if (convoy.Body != null) convoy.Seat(road, convoy.SeatAt);
            convoy.Body?.Drive(convoy.Aim);
        }

        // Siempre sobre su propia ruta: en su punto o, si ahí no puede, algo más adelante o atrás por la misma ruta.
        private bool Place(Convoy convoy, Ped player, out Vector3 road, out float heading)
        {
            road = Vector3.Zero;
            heading = 0f;
            var plan = convoy.Plan;
            if (plan == null)
            {
                convoy.Waiting = "sin ruta";
                Note(convoy, player);
                return false;
            }
            foreach (float shift in Shifts)
            {
                float s = Math.Max(0f, Math.Min(convoy.End, convoy.Progress + shift));
                var p = plan.PointAt(s);
                var t = plan.PointAt(s + 6f) - plan.PointAt(Math.Max(0f, s - 6f));
                t.Z = 0f;
                if (t.LengthSquared() < 0.01f) continue;
                t.Normalize();
                road = _roads.OnPlan(p, t);
                heading = (float)(Math.Atan2(-t.X, t.Y) * 180.0 / Math.PI);
                // Cerca y delante de los ojos no; lejos o tapado, sí.
                // Nunca dentro ni junto a un refugio, base o campamento (ni el camión ni su escolta, 35 m detrás).
                if (Config.SafeZones.Contains(road, 40f) || Config.SafeZones.Contains(road - t * 40f, 40f)) convoy.Waiting = "en un refugio";
                else if (!Spawn.Unseen(road, player.Position, 50f, 140f)) convoy.Waiting = "a la vista";
                else if (!_roads.Free(road, heading) || _corridors.Ahead(road, Roads.Along(heading), 60f) != null)
                    convoy.Waiting = "sin hueco";
                else
                {
                    convoy.SeatAt = s;
                    return true;
                }
            }
            convoy.Waiting = convoy.Waiting ?? "sin carretera";
            Note(convoy, player);
            return false;
        }

        // Por qué no sale: se apunta cada 6 s por camión para poder verlo después.
        private readonly Dictionary<string, int> _noted = new Dictionary<string, int>();

        private void Note(Convoy convoy, Ped player)
        {
            if (_noted.TryGetValue(convoy.Name, out int at) && Game.GameTime < at) return;
            _noted[convoy.Name] = Game.GameTime + 6000;
            Diagnostics.StuckLog.Add(convoy.At, $"sin aparecer ({convoy.Cargo.Name}): {convoy.Waiting}, a {convoy.At.DistanceTo2D(player.Position):0} m, avance {convoy.Progress:0}/{convoy.End:0}, ruta {(convoy.Plan == null ? "no" : "sí")}");
        }

        // Un camión que debería ir y lleva 30 s en el mismo sitio: se anota por qué y se le suelta.
        private static void Watch(Convoy convoy, ConvoyBody body)
        {
            int now = Game.GameTime;
            if (convoy.Stopped || convoy.Queued || body.Destroyed || body.Position.DistanceTo2D(convoy.WatchAt) > 3f)
            {
                convoy.WatchAt = body.Position;
                convoy.WatchSince = now;
                return;
            }
            if (now - convoy.WatchSince < 30000) return;
            convoy.WatchSince = now;
            Diagnostics.StuckLog.Add(body.Position, "vigilante: inmóvil 30 s → " + body.Unstick());
            // Conductor vivo y ruta pendiente: se repite la orden de conducción entera.
            body.Drive(convoy.Aim);
        }

        // Entrega: frena hasta su punto de parada, sin maniobras ni saltos; ahí para, descarga y sale hacia delante.
        /// <summary>No hace falta parar en el punto exacto: basta con quedar a unos metros, sin maniobrar adelante y atrás.</summary>
        private const float StopTolerance = Convoy.StopTolerance;

        private static void Park(Convoy convoy, ConvoyBody body)
        {
            // Solo para en el punto de su muelle: sin plan hasta él no hay entrega.
            bool near = convoy.Plan != null && convoy.Dock != null && convoy.StopRemaining <= StopTolerance;
            if (!near) return;
            body.Halt();
            if (body.Speed > 0.6f) return;
            // Con muelle sale recto por él. Sin muelle, la puerta del asentamiento queda delante: sale alejándose de ella (nunca a través).
            var away = convoy.At - convoy.Target;
            away.Z = 0f;
            var forward = convoy.Dock != null ? convoy.Dock.Forward : away.Length() > 1f ? away.Normalized : new Vector3(body.Forward.X, body.Forward.Y, 0f).Normalized;
            string muelle = convoy.Dock != null ? convoy.Dock.id : "sin muelle";
            Diagnostics.StuckLog.Add(body.Position, $"[{convoy.Tag}] parado en la entrega ({muelle}), a {convoy.StopRemaining:0.0} m de su punto");
            convoy.Onward = forward;
            convoy.NextPlan = 0;
            convoy.Retire();
            convoy.Arrived();
            body.Hold();
        }

        // Antes de llegar comprueba que el muelle sigue libre; si no, prueba otro (o va sin muelle). Nunca salta.
        private void CheckDock(Convoy convoy, ConvoyBody body)
        {
            var dock = convoy.Dock;
            if (dock == null || convoy.DockChecked || convoy.Stopped || convoy.StopRemaining > 250f) return;
            convoy.DockChecked = true;
            if (_roads.Free(dock.Stop, dock.rumbo, body.Handles)) return;
            Diagnostics.StuckLog.Add(dock.Stop, $"[{convoy.Tag}] muelle {dock.id} bloqueado en vivo: se prueba otro");
            convoy.DockSkip++;
            convoy.Dock = null;
            convoy.NextPlan = 0;
            convoy.Retire();
        }

        private const int CheckMs = 3000;

        private void Run(Convoy convoy, Ped player, IReadOnlyList<Ped> threats)
        {
            var body = convoy.Body;
            // Coherencia cada pocos segundos: sin camión no hay nada que mostrar (se limpia conductor, escolta y marcador).
            if (body.TruckGone)
            {
                Diagnostics.StuckLog.Add(convoy.At, $"[{convoy.Tag}] camión desaparecido (lo borró el juego): se limpia el resto");
                Diagnostics.Breadcrumb.Step("camión incoherente: limpieza");
                if (!convoy.Wrecked) _replace.Add(Game.GameTime + ConvoySettings.ReplaceMs);
                body.Delete();
                convoy.Body = null;
                _convoys.Remove(convoy);
                return;
            }
            if (Game.GameTime >= convoy.CheckAt)
            {
                convoy.CheckAt = Game.GameTime + CheckMs;
                body.Reseat();
            }
            if (!body.Destroyed)
            {
                convoy.Follow(body.Position);
            }
            else if (!convoy.Wrecked)
            {
                convoy.Wrecked = true;
                body.OnDestroyed();
                UltimoRefugio.Ui.Notices.Info($"Un transporte de {convoy.Cargo.Name.ToLower()} ha caído.");
                _replace.Add(Game.GameTime + ConvoySettings.ReplaceMs);
            }
            if (body.TakeOnward() is Vector3 onward)
            {
                convoy.Onward = onward;
                convoy.NextPlan = 0;
                convoy.Retire();
            }
            // Con el destino ocupado espera parado; cuando se libera, sigue.
            if (convoy.Queued && !convoy.QueueHeld)
            {
                convoy.QueueHeld = true;
                body.Halt();
                Diagnostics.StuckLog.Add(convoy.At, $"entrega ocupada: esperando órdenes de refugio ({convoy.Remaining:0} m del destino)");
            }
            else if (!convoy.Queued && convoy.QueueHeld)
            {
                convoy.QueueHeld = false;
                if (!convoy.Stopped) body.Release();
            }
            Watch(convoy, body);
            convoy.Heading = convoy.Stopped ? (Vector3?)null : new Vector3(body.Forward.X, body.Forward.Y, 0f).Normalized;
            body.Update(convoy.Aim, threats);
            if (body.TakeBlocked() is Vector3 cut)
            {
                _roads.Close(cut);
                _planner.Learn(cut);
            }
            CheckDock(convoy, body);
            if (!convoy.Wrecked && !convoy.Stopped)
            {
                if (convoy.Final) Park(convoy, body);
                else if (convoy.At.DistanceTo2D(convoy.Target) < ConvoySettings.ArriveRadius)
                {
                    convoy.Arrived();
                    if (!convoy.Stopped) body.Drive(convoy.Aim);
                }
            }
            else if (convoy.Stopped) body.Hold();
            // Con cuerpo nunca salta de sitio: solo se retira lejos, o sin paso y sin que se vea.
            if (convoy.At.DistanceTo2D(player.Position) <= ConvoySettings.HideAt && !body.Retire) return;
            Diagnostics.StuckLog.Add(convoy.At, $"[{convoy.Tag}] se retira (a {convoy.At.DistanceTo2D(player.Position):0} m, retirada {body.Retire}, {body.Status})");
            body.Delete();
            convoy.Body = null;
            if (convoy.Wrecked) _convoys.Remove(convoy);
        }
    }
}
