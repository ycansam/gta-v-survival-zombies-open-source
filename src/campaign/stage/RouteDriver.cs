using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Convoys;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>
    /// Lleva un vehículo de misión a un punto como los camiones: ruta propia por la red de carreteras y puntos cercanos
    /// sobre ella. Atascado, se le adelanta por la misma ruta (nunca en línea recta ni marcha atrás).
    /// </summary>
    internal sealed class RouteDriver
    {
        private const float Arrive = 10f, OffRoute = 40f, Hop = 15f, Gain = 20f, Bend = 0.45f, SharpBend = 1.05f;
        private const float BendSpeed = 10f, SharpBendSpeed = 7f;
        private const int StuckMs = 6000, NoGainMs = 20000, LogMs = 10000;

        private readonly RoadGraph _graph;
        private readonly Vector3 _target;
        private Task<List<Vector3>> _pending;
        private Corridor _route;
        private Orders _orders;
        private Ped _driver;
        private Vehicle _vehicle;
        private float _s, _gainedAt;
        private int _stoppedSince, _gainedSince, _nextLog;
        private bool _arrived;

        public RouteDriver(RoadGraph graph, Vector3 target)
        {
            _graph = graph;
            _target = target;
        }

        /// <summary>La próxima orden se da entera.</summary>
        public void Reissue(string why)
        {
            _orders?.Reset();
            Log("reorden: " + why);
        }

        /// <summary>Cada fotograma; con velocidad 0 se detiene.</summary>
        public void Update(Ped driver, Vehicle vehicle, float speed)
        {
            if (_orders == null || driver != _driver || vehicle != _vehicle) Take(driver, vehicle);
            var at = vehicle.Position;
            if (speed <= 0f || _arrived || at.DistanceTo2D(_target) <= Arrive)
            {
                if (speed > 0f && !_arrived) Log($"llegada a {Text(_target)}");
                _arrived = _arrived || speed > 0f;
                _stoppedSince = _gainedSince = 0;
                _orders.Halt();
                return;
            }
            if (_route == null && !Plan(at, vehicle)) return;
            _s = _route.Along(at, _s - 60f, _s + 200f, out float lateral);
            if (lateral > OffRoute)
            {
                Log($"fuera de la ruta ({lateral:0} m), se recalcula");
                _route = null;
                _orders.Reset();
                return;
            }
            float cap = Math.Min(speed, BendCap());
            _orders.Follow(RouteFollower.Aim(_route, _s, _route.Length, vehicle.Speed), cap);
            _orders.Speed(cap);
            if (Game.GameTime >= _nextLog)
            {
                _nextLog = Game.GameTime + LogMs;
                Log($"en {Text(at)}, faltan {_route.Length - _s:0} m por ruta ({at.DistanceTo2D(_target):0} m en recta)");
            }
            Unstick(vehicle);
        }

        private void Take(Ped driver, Vehicle vehicle)
        {
            _driver = driver;
            _vehicle = vehicle;
            _orders = new Orders(driver, vehicle);
            _route = null;
            _pending = null;
            Function.Call(Hash.SET_DRIVER_ABILITY, driver, 1f);
            Function.Call(Hash.SET_DRIVER_AGGRESSIVENESS, driver, 0.6f);
            vehicle.IsEngineRunning = true;
            Log($"conductor al volante, origen {Text(vehicle.Position)}, destino {Text(_target)}");
        }

        // La ruta se calcula en otro hilo; sin red de carreteras se va en línea recta al destino.
        private bool Plan(Vector3 at, Vehicle vehicle)
        {
            if (_graph.Failed)
            {
                Set(new List<Vector3> { at, _target }, vehicle);
                return true;
            }
            if (!_graph.Ready) return false;
            if (_pending == null)
            {
                int from = _graph.NearestAhead(at, vehicle.ForwardVector), to = _graph.Nearest(_target);
                var graph = _graph;
                _pending = Task.Run(() => RouteFinder.Find(graph, null, from, to));
                return false;
            }
            if (!_pending.IsCompleted) return false;
            var points = _pending.Status == TaskStatus.RanToCompletion ? _pending.Result : null;
            _pending = null;
            if (points == null || points.Count == 0)
            {
                Log("sin ruta por carretera, en línea recta");
                points = new List<Vector3> { at };
            }
            // El destino puede estar apartado de la calle: la ruta acaba en él.
            if (points[points.Count - 1].DistanceTo2D(_target) > 3f) points.Add(_target);
            if (points.Count < 2 || points[0].DistanceTo2D(at) > 3f) points.Insert(0, at);
            Set(points, vehicle);
            return true;
        }

        private void Set(List<Vector3> points, Vehicle vehicle)
        {
            _route = new Corridor("campaña", points);
            _s = 0f;
            _gainedAt = 0f;
            _gainedSince = _stoppedSince = 0;
            // Parado mirando al revés que la ruta: se le encara para que no empiece maniobrando hacia atrás.
            var way = _route.PointAt(Math.Min(_route.Length, 12f)) - _route.PointAt(0f);
            way.Z = 0f;
            if (vehicle.Speed < 1f && way.LengthSquared() > 1f && Vector3.Dot(way.Normalized, vehicle.ForwardVector) < -0.3f)
            {
                vehicle.Heading = way.ToHeading();
                Log("se encara con la ruta");
            }
            Log($"ruta de {_route.Length:0} m, {points.Count} puntos");
        }

        private float BendCap()
        {
            var near = _route.PointAt(_s + 4f) - _route.PointAt(_s);
            var far = _route.PointAt(Math.Min(_route.Length, _s + 36f)) - _route.PointAt(Math.Min(_route.Length, _s + 30f));
            near.Z = far.Z = 0f;
            if (near.LengthSquared() < 1f || far.LengthSquared() < 1f) return float.MaxValue;
            double angle = Math.Acos(Math.Max(-1f, Math.Min(1f, Vector3.Dot(near.Normalized, far.Normalized))));
            return angle > SharpBend ? SharpBendSpeed : angle > Bend ? BendSpeed : float.MaxValue;
        }

        // Parado o sin avanzar por la ruta: unos metros adelante sobre ella.
        private void Unstick(Vehicle vehicle)
        {
            int now = Game.GameTime;
            if (_gainedSince == 0 || _s >= _gainedAt + Gain) { _gainedAt = _s; _gainedSince = now; }
            if (vehicle.Speed > 1.5f) _stoppedSince = 0;
            else if (_stoppedSince == 0) _stoppedSince = now;
            bool stopped = _stoppedSince != 0 && now - _stoppedSince >= StuckMs;
            if (!stopped && now - _gainedSince < NoGainMs) return;
            _stoppedSince = _gainedSince = 0;
            float s = Math.Min(_route.Length, _s + Hop);
            var to = _route.PointAt(s);
            var way = _route.PointAt(Math.Min(_route.Length, s + 3f)) - _route.PointAt(s - 3f);
            vehicle.Position = to;
            if (way.LengthSquared() > 0.01f) vehicle.Heading = way.ToHeading();
            vehicle.PlaceOnGround();
            _s = s;
            Reissue(stopped ? "parado, se le adelanta por la ruta" : "sin avanzar, se le adelanta por la ruta");
        }

        private static void Log(string text) => StuckLog.Trace("campaña: conducción: " + text);

        private static string Text(Vector3 at) => $"({at.X:0},{at.Y:0},{at.Z:0})";
    }
}
