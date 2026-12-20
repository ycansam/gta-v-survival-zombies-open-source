using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.Math;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Decide UN modo por tick y es el único que ordena a través de <see cref="Orders"/>.
    /// Prioridad: recuperar > pasillo > bloqueado > rodeo > crucero.
    /// </summary>
    internal sealed class Arbiter
    {
        private enum Mode { Cruise, Detour, Passage, Recover, Blocked, Turn, Ghost }

        private const float DetourAt = 80f, Unnoticed = 150f;
        private const int Cool = 800, ReportMs = 10000, BlockedMs = 15000;

        private readonly Vehicle _truck, _trailer;
        private readonly Orders _orders;
        private readonly PathSweep _sweep;
        private readonly Fan _fan;
        private readonly Governor _governor = new Governor();
        private readonly Detour _detour = new Detour();
        private readonly Passage _passage = new Passage();
        private readonly Recover _recover;
        private readonly Unjam _unjam;
        private readonly Turnaround _turn;
        private readonly Ghost _ghost;
        private int _ghostCool;
        private Vector3? _onward;
        private Corridor _sRoute;
        private float _lastLateral;
        private int _lostSince, _noDetourUntil, _contactSince;
        private int _turnSince;
        private const int TurnMaxMs = 60000, GhostWaitMs = 60000;
        private int _levelSince;

        // Atravesar lo que estorba y enderezar el conjunto es el último recurso: solo tras ~25 s atascado de verdad.
        private bool GhostDue(int now) => _levelSince != 0 && now - _levelSince >= GhostWaitMs;
        private float _sLast;
        private Corridor _route;
        private int _bypassCool;
        private int _wrongSince, _turnCool, _turnFails;
        private readonly Corridors _corridors;
        private readonly Occupancy _occupancy;
        private readonly Escort _escort;
        private Mode _mode = Mode.Cruise;
        private Vector3? _blocked;
        private const int BlockedPatience = 6000, RepeatMs = 60000;
        private readonly List<int> _blockedAts = new List<int>();
        private const int StartGrace = 8000;
        private int _logAt;
        private int _reported, _detourCool, _blockedAt, _planSeen;

        public Arbiter(Vehicle truck, Vehicle trailer, Orders orders, PathSweep sweep, Fan fan, Recover recover,
            Corridors corridors, Occupancy occupancy, Escort escort, Turnaround turn, Ghost ghost)
        {
            _turn = turn;
            _ghost = ghost;
            _truck = truck;
            _trailer = trailer;
            _orders = orders;
            _sweep = sweep;
            _fan = fan;
            _recover = recover;
            _unjam = new Unjam(truck, trailer);
            _corridors = corridors;
            _occupancy = occupancy;
            _escort = escort;
            _side = new SideClear(sweep.Probe, truck);
            _lanes = new LaneScan(sweep.Probe, truck);
        }

        private readonly SideClear _side;
        private readonly LaneScan _lanes;

        public IEnumerable<(Vector3 From, Vector3 To, System.Drawing.Color Color)> SideLines() => _side.Lines();

        /// <summary>No hay manera y nadie lo ve: vuelve a ser un punto en el mapa.</summary>
        public bool Retire { get; private set; }

        /// <summary>
        /// No hay sitio para dar la vuelta aquí: dirección en la que sigue de frente para que el GPS le dé una ruta que
        /// la dé más adelante (en un cruce o a la vuelta de la manzana).
        /// </summary>
        public Vector3? TakeOnward()
        {
            var way = _onward;
            _onward = null;
            return way;
        }

        public Vector3? TakeBlocked()
        {
            var cut = _blocked;
            _blocked = null;
            return cut;
        }

        public Vector3? Aim => _passage.Active ? _passage.Aim : _detour.Active ? _detour.Aim : (Vector3?)null;

        public IEnumerable<(Vector3 From, Vector3 To, Color Color)> Lines => _sweep.Lines().Concat(_side.Lines()).Concat(_fan.Rays()).Concat(_detour.Lines);

        public string Status => $"{Name()}{(_detour.Why != null ? " [" + _detour.Why + "]" : "")} · v {_truck.Speed:0}/{_orders.Commanded:0}"
            + $" fijo {(_sweep.FixedAt < 999f ? _sweep.FixedAt.ToString("0") + (_sweep.Full ? " total" : " parcial") : "-")}"
            + $" curva {(_sweep.CurveSpeed < 99f ? _sweep.CurveSpeed.ToString("0") + "@" + _sweep.CurveDist.ToString("0") : "-")}"
            + $" art {Articulation():0}° intentos {_recover.Tries}" + (_unjam.Level > 0 ? $" ATASCO nivel {_unjam.Level}" : "");

        /// <summary>Qué hay delante (si es fijo), para los logs.</summary>
        public string Ahead => _sweep.FixedWhy;

        /// <summary>Para enlazar sus líneas en los logs.</summary>
        public string Tag
        {
            get => _tag;
            set
            {
                _tag = value;
                _turn.Tag = value;
            }
        }

        private string _tag = "";
        private Mode _loggedMode;
        private string _loggedName = "";

        /// <summary>Anota cada cambio de modo (y de variante, como rodeo o rodeo planeado) con el estado completo.</summary>
        public void LogChange()
        {
            string name = Name();
            if (_mode == _loggedMode && name == _loggedName) return;
            Diagnostics.StuckLog.Add(_truck.Position, $"[{_tag}] modo {_loggedName} → {name} · {Status}{(_sweep.FixedWhy != null ? " · obstáculo: " + _sweep.FixedWhy : "")}");
            _loggedMode = _mode;
            _loggedName = name;
        }

        /// <summary>Tras una parada o un cambio de ruta se vuelve a dar todo.</summary>
        public void Reset()
        {
            _mode = Mode.Cruise;
            _detour.Stop();
            _passage.Stop();
            _recover.Cancel();
            _turn.Cancel();
            _ghost.End();
            _unjam.Cancel();
            _orders.Reset();
            // Tras cargar o descargar arranca despacio, y a menudo con media vuelta por delante.
            Pause(StartGrace);
        }

        /// <summary>Una línea con todo lo que decide el camión, para la traza en vivo.</summary>
        public string Trace => $"{Name()} orden={_orders.Mode} v={_truck.Speed:0.0}/{_orders.Commanded:0.0} s={_sLast:0} lat={_lastLateral:0}"
            + $" fijo={(_sweep.FixedAt < 999f ? _sweep.FixedAt.ToString("0") : "-")} movil={(_sweep.MovingAt < 999f ? _sweep.MovingAt.ToString("0") + "@" + _sweep.MovingSpeed.ToString("0") : "-")}"
            + $" curva={(_sweep.CurveSpeed < 99f ? _sweep.CurveSpeed.ToString("0") + "@" + _sweep.CurveDist.ToString("0") : "-")} gov={_governor.Target:0.0} art={Articulation():0} atasco={_unjam.Level}";

        private void Log(string kind, string cause, float s, float lateral, float facing) =>
            Diagnostics.StuckLog.Add(_truck.Position, $"GIRO {kind} por {cause} s={s:0} lat={lateral:0} aim={facing:0.00} v={_truck.Speed:0.0} {Status}");

        /// <summary>Cada fotograma, lo que va a mano.</summary>
        public void Frame()
        {
            if (_mode == Mode.Ghost) _ghost.Step(_route);
        }

        // Lleva rato casi parado y la ruta sale hacia el lado contrario: hay que dar la vuelta.
        private bool WrongWay(Corridor route, float sTruck, float lateral, float facing, int now)
        {
            if (route == null || now < _turnCool || _truck.Speed > 3f || lateral > 25f || facing > -0.3f) return Reset0();
            var way = route.PointAt(sTruck + 40f) - route.PointAt(sTruck + 5f);
            way.Z = 0f;
            var forward = new Vector3(_truck.ForwardVector.X, _truck.ForwardVector.Y, 0f);
            if (way.LengthSquared() < 1f || Vector3.Dot(Vector3.Normalize(way), forward.Normalized) > -0.5f) return Reset0();
            if (_wrongSince == 0) _wrongSince = now;
            return now - _wrongSince > 3000;
        }

        private bool Reset0()
        {
            _wrongSince = 0;
            return false;
        }

        private void Pause(int ms)
        {
            _recover.Pause(ms);
            _unjam.Pause(ms);
        }

        public void Tick(Vector3 aim, Corridor route, int planVersion, float end)
        {
            int now = Game.GameTime;
            _route = route;
            _sweep.Route = route;
            _sweep.Hint = route != null && route == _sRoute ? _sLast : -1f;
            _sweep.Scan();
            foreach (var hit in _fan.Hits()) _occupancy.MarkDisk(hit, 1.2f, Occupancy.SeenMs);
            float art = Articulation();
            float lateral = 0f, sTruck = 0f;
            if (route != null)
            {
                // Cerca de donde iba: una ruta que pasa cerca de sí misma no lo confunde.
                sTruck = route != _sRoute ? route.Along(_truck.Position, out lateral)
                    : route.Along(_truck.Position, _sLast - 30f, _sLast + 80f, out lateral);
                _sRoute = route;
                _sLast = sTruck;
                _lastLateral = lateral;
            }

            // El por si acaso corre aparte: solo actúa si sigue atascado después de todo lo demás.
            // El rumbo de la ruta cerca del camión, no un punto lejano que en las curvas queda de lado.
            var way = (route != null ? route.PointAt(sTruck + 20f) : aim) - _truck.Position;
            way.Z = 0f;
            bool aligned = way.LengthSquared() < 1f || Vector3.Dot(Vector3.Normalize(way), new Vector3(_truck.ForwardVector.X, _truck.ForwardVector.Y, 0f).Normalized) > 0.8f;
            _unjam.Update(_mode == Mode.Recover, _mode == Mode.Blocked, _sweep.FixedAt, aligned);
            // Media vuelta: el destino queda atrás y no hay nada delante; maniobrar despacio no es un atasco.
            float facing = way.LengthSquared() < 1f ? 1f : Vector3.Dot(Vector3.Normalize(way), new Vector3(_truck.ForwardVector.X, _truck.ForwardVector.Y, 0f).Normalized);
            // Pegado a algo estático que los rayos ven (valla, cartel, restos) y sin avanzar: no se insiste de frente.
            // Se marca el punto como ocupado y se rehace el tramo (unos 50 m): atrás y rodeo desde otro ángulo.
            if ((_mode == Mode.Cruise || _mode == Mode.Detour) && _sweep.FixedAt < 9f && _truck.Speed < 1.2f && _orders.Commanded > 3f)
            {
                if (_contactSince == 0) _contactSince = now;
                if (now - _contactSince > 900)
                {
                    _contactSince = 0;
                    _occupancy.MarkDisk(_sweep.FixedPoint, 2.5f, Occupancy.MapMs);
                    Log("contacto", "estático delante", sTruck, lateral, facing);
                    Crash(sTruck);
                    if (_mode == Mode.Turn) return;
                }
            }
            else _contactSince = 0;
            if (_unjam.Back && _mode != Mode.Recover && _mode != Mode.Passage && _mode != Mode.Turn)
            {
                Crash(sTruck);
                if (_mode == Mode.Turn) return;
            }
            if (_unjam.GiveUp) Retire = true;
            if (_unjam.Level > 0 && now >= _logAt)
            {
                _logAt = now + 4000;
                Diagnostics.StuckLog.Add(_truck.Position, Status);
            }
            if (_unjam.Nudge && _mode != Mode.Passage && _mode != Mode.Turn)
            {
                // Parado sin nada delante: se vuelve a dar la orden entera.
                _detour.Stop();
                _mode = Mode.Cruise;
                _orders.Reset();
            }
            if (_mode == Mode.Ghost)
            {
                Pause(500);
                if (!_ghost.Done) return;
                _ghost.End();
                _ghostCool = now + 30000;
                Resume();
            }
            if (_unjam.Level > 0) { if (_levelSince == 0) _levelSince = now; } else _levelSince = 0;
            // Una media vuelta o un rodeo planeado que lleva 60 s sin salir del sitio no es una maniobra: es un atasco.
            if (_mode == Mode.Turn) { if (_turnSince == 0) _turnSince = now; } else _turnSince = 0;
            bool turnStuck = _mode == Mode.Turn && now - _turnSince > TurnMaxMs;
            if (turnStuck && route != null && now >= _ghostCool)
            {
                Diagnostics.StuckLog.Add(_truck.Position, $"[{_tag}] maniobra de 60 s sin salir del sitio: suelta y aligera lo que estorba");
                _turn.Cancel();
                _turnSince = 0;
                _turnCool = now + 15000;
                _ghostCool = now + 30000;
                _mode = Mode.Cruise;
                _orders.Free();
                _unjam.SoftenNow();
                Pause(500);
                return;
            }
            else if (_unjam.Level >= 2 && route != null && now >= _ghostCool && _mode != Mode.Turn && GhostDue(now))
            {
                // Nada de lo anterior ha servido: se suelta y aligera lo que estorba para que el camión lo arrastre.
                _ghostCool = now + 30000;
                _unjam.SoftenNow();
            }
            if (_mode == Mode.Turn)
            {
                Pause(500);
                switch (_turn.Update(route, sTruck))
                {
                    case TurnResult.Running:
                        return;
                    case TurnResult.Done:
                        _turnFails = 0;
                        _turnCool = now + 15000;
                        if (_turn.Bypass) _bypassCool = now + 45000;
                        Resume();
                        break;
                    default:
                        if (_turn.Bypass)
                        {
                            // La maniobra planeada no ha podido: el respaldo de siempre, y no se vuelve a intentar enseguida.
                            _bypassCool = now + 30000;
                            Reverse(sTruck);
                            return;
                        }
                        // Sin manera de girar aquí: que lo intente la conducción del juego y, si nadie mira, se retira.
                        _turnCool = now + 20000;
                        _onward = new Vector3(_truck.ForwardVector.X, _truck.ForwardVector.Y, 0f).Normalized;
                        if (++_turnFails >= 2 && !_truck.IsOnScreen) Retire = true;
                        Resume();
                        break;
                }
            }
            else if (WrongWay(route, sTruck, lateral, facing, now) && _mode != Mode.Recover && _mode != Mode.Passage && _mode != Mode.Blocked)
            {
                _detour.Stop();
                _recover.Cancel();
                _orders.Free();
                _unjam.Cancel();
                Log("vuelta", "wrongway", sTruck, lateral, facing);
                _turn.Begin(route, sTruck);
                Pause(500);
                _mode = Mode.Turn;
                return;
            }
            // Vigilante de la IA: si en rodeo se aparta de la ruta y no vuelve, se abandona el rodeo y se sigue la ruta;
            // nunca se gira por esto: la maniobra de giro es solo para cuando el camión no puede hacer nada más.
            if (route != null && (_mode == Mode.Detour || _mode == Mode.Cruise) && lateral > 4f && _truck.Speed < 9f)
            {
                if (_lostSince == 0) _lostSince = now;
                int lost = now - _lostSince;
                if (lost > 1800 && _mode == Mode.Detour)
                {
                    _detour.Stop();
                    _noDetourUntil = now + 3500;
                    Log("ruta", "perdida de ruta (rodeo abandonado)", sTruck, lateral, facing);
                    _mode = Mode.Cruise;
                }
            }
            else _lostSince = 0;
            if (_mode == Mode.Recover && !Recovering(sTruck)) return;
            Ram(now);
            if (_mode != Mode.Recover && _mode != Mode.Blocked && !_ramming && _recover.Needed(_orders.Commanded, _truck.Speed, _sweep.FixedAt))
            {
                Crash(sTruck);
                if (_mode == Mode.Recover || _mode == Mode.Blocked || _mode == Mode.Turn) return;
            }
            // Los rayos laterales se lanzan en todos los modos que avanzan por la ruta, también en las curvas.
            if (route != null) _side.Update(route, sTruck, end, RouteFollower.AimAt(sTruck, end, _truck.Speed), _tag);
            _detour.SideAt = _side.ShiftAt;
            if (route != null) _lanes.Update(route, sTruck, end, _tag);
            if (_passage.Active)
            {
                _mode = Mode.Passage;
                if (_passage.Update(_orders, _truck)) Resume();
                return;
            }
            if (_mode != Mode.Blocked && _corridors.Ahead(_truck.Position + _truck.ForwardVector * 4f, _truck.ForwardVector) is var (lane, sign))
            {
                _detour.Stop();
                _passage.Begin(lane, sign);
                _mode = Mode.Passage;
                _passage.Update(_orders, _truck);
                return;
            }
            if (_mode == Mode.Blocked)
            {
                Blocked(aim, planVersion);
                if (_mode == Mode.Blocked) return;
            }
            if (_mode == Mode.Detour || !_detour.Active && now >= _noDetourUntil && ShouldDetour(sTruck, art, route))
            {
                if (!_detour.Active)
                {
                    _detour.Begin(sTruck, _sweep.FixedAt < 999f ? _sweep.FixedAt : -1f, false);
                    _mode = Mode.Detour;
                }
                if (Detouring(sTruck, art, route)) return;
            }
            _mode = Mode.Cruise;
            float v = _governor.Compute(_sweep, art, Limit);
            // Sin nada fijo cerca ni nada que se mueva justo delante, nunca se queda parado por prudencia.
            if (_sweep.FixedAt > Creeping && _sweep.MovingAt > 30f && Math.Abs(art) < 35f) v = Math.Max(v, CreepSpeed);
            if (route != null)
            {
                _orders.Follow(RouteFollower.Aim(route, sTruck, end, _truck.Speed, Math.Abs(_lanes.Offset) > 0.15f ? _lanes.Offset : _side.Shift), v);
            }
            else _orders.Cruise(aim, v);
            _orders.Speed(v);
        }

        private const float Creeping = 40f, CreepSpeed = 5f;

        /// <summary>Velocidad máxima ahora: la de crucero, o menos al maniobrar.</summary>
        public float Cap { get; set; } = Config.ConvoySettings.Speed;

        private float Limit => Cap;

        private string Name()
        {
            switch (_mode)
            {
                case Mode.Detour: return "rodeo";
                case Mode.Passage: return "pasillo";
                case Mode.Recover: return "recuperar";
                case Mode.Blocked: return "bloqueado";
                case Mode.Turn: return (_turn.Bypass ? "rodeo planeado " : "media vuelta ") + _turn.Why;
                case Mode.Ghost: return "atravesando";
                default: return "crucero";
            }
        }

        private bool ShouldDetour(float sTruck, float art, Corridor route)
        {
            int now = Game.GameTime;
            if (now < _detourCool) return false;
            // Las curvas y los cruces los toma la conducción del juego frenando (Governor); rodeo solo si hay algo fijo.
            // Un muro que solo roza un lado de la franja y está lejos (salidas de autovía, curvas con vallas) no pide rodeo:
            // el seguidor con el desplazamiento lateral (SideClear) ya lo esquiva sin salirse de la ruta.
            return _sweep.FixedAt <= DetourAt && (_sweep.Full || _sweep.FixedAt <= 35f);
        }

        // Verdadero si el rodeo manda en este tick.
        private bool Detouring(float sTruck, float art, Corridor route)
        {
            var result = _detour.Update(_truck, art, _fan, _occupancy, route, _sweep);
            switch (result)
            {
                case DetourResult.Running:
                    _orders.Path(_detour.Aim, _detour.Speed);
                    _orders.Speed(_detour.Speed);
                    return true;
                case DetourResult.NoWay when _sweep.FixedAt >= 999f:
                    // No hay nada que rodear (un cruce cerrado, una V): que lo tome la conducción del juego, ya recolocado.
                    _detour.Stop();
                    _detourCool = Game.GameTime + 5000;
                    Resume();
                    return false;
                case DetourResult.NoWay:
                    if (_detour.Fence is Vector3 fenceAt) _occupancy.MarkDisk(fenceAt, 2.5f, Occupancy.MapMs);
                    EnterBlocked(_sweep.FixedAt < 999f ? _sweep.FixedPoint : _truck.Position + _truck.ForwardVector * 18f);
                    return true;
                case DetourResult.Timeout:
                    _detour.Stop();
                    // La maniobra de giro es solo para atascos extremos: si el camión sigue avanzando y no hay nada fijo delante, se sigue la ruta.
                    if (_truck.Speed > 2.5f && _sweep.FixedAt > 25f)
                    {
                        _detourCool = Game.GameTime + Cool;
                        Resume();
                        return false;
                    }
                    Crash(sTruck);
                    return _mode != Mode.Cruise;
                default:
                    _detour.Stop();
                    _detourCool = Game.GameTime + Cool;
                    Resume();
                    return false;
            }
        }

        // Un golpe o un atasco: atrás si hay sitio, y después a rodear con lo tocado ya apuntado.
        private bool _ramming;
        private int _ramScan;

        // Lo empujable se embiste: se suelta antes de llegar y, mientras se empuja, no se frena ni se da marcha atrás; más potencia hasta que ceda.
        private void Ram(int now)
        {
            if ((_mode == Mode.Cruise || _mode == Mode.Detour) && now >= _ramScan)
            {
                _ramScan = now + 500;
                Loosen.Rams(_truck, _trailer);
            }
            bool push = (_mode == Mode.Cruise || _mode == Mode.Detour) && _sweep.PushAt < 8f && _sweep.FixedAt > 12f;
            if (push && !_ramming) Function.Call(Hash.SET_VEHICLE_CHEAT_POWER_INCREASE, _truck, 1.8f);
            else if (!push && _ramming) Function.Call(Hash.SET_VEHICLE_CHEAT_POWER_INCREASE, _truck, 1f);
            _ramming = push;
        }

        private void Crash(float sTruck)
        {
            int now = Game.GameTime;
            // Primero se intenta una maniobra planeada sobre el suelo real: atrás, adelante, rodeando lo que estorba.
            // Esta maniobra (el camión se coloca y gira «a mano» sobre su eje) es de situación crítica: solo cuando la marcha atrás
            // del juego ya ha fallado varias veces o el desatasco lleva rato sin soltarlo. Un choque normal no la activa.
            if (_route != null && now >= _bypassCool && _mode != Mode.Turn && (_recover.Tries >= 3 || _unjam.Level >= 2))
            {
                _detour.Stop();
                _recover.Cancel();
                _orders.Free();
                _unjam.Cancel();
                Log("rodeo", _mode.ToString(), sTruck, 0f, 0f);
                _turn.Begin(_route, sTruck, true);
                Pause(500);
                _mode = Mode.Turn;
                return;
            }
            Reverse(sTruck);
        }

        // Respaldo: marcha atrás con la conducción del juego y después un rodeo local.
        private void Reverse(float sTruck)
        {
            _detour.Stop();
            _occupancy.MarkDisk(_recover.Contact == Vector3.Zero ? _truck.Position + _truck.ForwardVector * (_fan.Nose + 2f) : _recover.Contact,
                2f, Occupancy.MapMs);
            switch (_recover.Begin(_orders, _escort))
            {
                case RecoverResult.Running:
                    _mode = Mode.Recover;
                    _occupancy.MarkDisk(_recover.Contact, 3f, Occupancy.MapMs);
                    break;
                case RecoverResult.Skipped:
                    _occupancy.MarkDisk(_recover.Contact, 3f, Occupancy.MapMs);
                    ForceDetour(sTruck);
                    break;
                default:
                    EnterBlocked(_truck.Position + _truck.ForwardVector * 18f);
                    break;
            }
        }

        private bool Recovering(float sTruck)
        {
            if (_recover.Update(_orders) == RecoverResult.Running) return false;
            // Sin nada delante, atrás era para coger otro ángulo: se vuelve a conducir, no a rodear.
            if (_sweep.FixedAt >= 999f)
            {
                _detourCool = Game.GameTime + 5000;
                Resume();
                return false;
            }
            ForceDetour(sTruck);
            return true;
        }

        private void ForceDetour(float sTruck)
        {
            _detour.Begin(sTruck, -1f, true);
            _mode = Mode.Detour;
        }

        private void EnterBlocked(Vector3 at)
        {
            int now = Game.GameTime;
            _detour.Stop();
            if (now >= _reported)
            {
                _reported = now + ReportMs;
                _blocked = at;
            }
            _blockedAts.RemoveAll(t => now - t > RepeatMs);
            _blockedAts.Add(now);
            // A la segunda vez no se espera más: se avisa del corte y se empuja para pasar.
            if (_blockedAts.Count >= 2)
            {
                _mode = Mode.Cruise;
                _orders.Reset();
                _unjam.Insist(12000);
                return;
            }
            _mode = Mode.Blocked;
            _blockedAt = now;
            _planSeen = int.MinValue;
            _orders.Halt();
        }

        // Parado hasta que el GPS dé otra ruta; entonces sigue, da la vuelta o desaparece si nadie mira.
        private void Blocked(Vector3 aim, int planVersion)
        {
            _orders.Halt();
            if (_planSeen == int.MinValue) _planSeen = planVersion;
            bool hidden = !_truck.IsOnScreen && _truck.Position.DistanceTo(Game.Player.Character.Position) > Unnoticed;
            if (planVersion != _planSeen)
            {
                var way = aim - _truck.Position;
                bool ahead = way.X * _truck.ForwardVector.X + way.Y * _truck.ForwardVector.Y > 0f;
                if (ahead || !hidden)
                {
                    Resume();
                    return;
                }
            }
            if (hidden && Game.GameTime - _blockedAt > BlockedMs) Retire = true;
            // Esperar parado no es una opción: pasado un rato, a intentarlo.
            else if (Game.GameTime - _blockedAt > BlockedPatience) Resume();
        }

        private void Resume()
        {
            _mode = Mode.Cruise;
            _orders.Reset();
            _escort.Follow(_truck);
        }

        private float Articulation()
        {
            if (_trailer == null || !_trailer.Exists()) return 0f;
            var a = _truck.ForwardVector;
            var b = _trailer.ForwardVector;
            return (float)(Math.Atan2(a.X * b.Y - a.Y * b.X, a.X * b.X + a.Y * b.Y) * 180.0 / Math.PI);
        }
    }
}
