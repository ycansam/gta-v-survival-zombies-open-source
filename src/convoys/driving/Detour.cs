using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    internal enum DetourResult { Running, Finished, NoWay, Timeout }

    /// <summary>
    /// Rodeo planificado a unos 80 m: traza un camino en la rejilla, comprueba que el remolque lo hace y da el
    /// punto y la velocidad a seguir. No toca el juego: las órdenes las da quien lo usa.
    /// </summary>
    internal sealed class Detour
    {
        private const float Window = 170f, Past = 20f, Fast = 10f, Slow = 7f, Slack = 4f, NoWayAt = 60f, ClearAt = 60f, Rejoin = 30f;
        private int _calmSince;
        private const int PlanMs = 700, RefreshMs = 2000, LimitMs = 25000;
        private static readonly float[] Margins = { 3f, 2f };

        private readonly LocalPlanner _planner = new LocalPlanner();
        private Corridor _path;
        private float _obstacleAt, _speed = Slow;
        private int _begun, _planned, _fails;
        private bool _forced;

        public bool Active { get; private set; }
        public Vector3 Aim { get; private set; }
        public float Speed => _speed;
        public string Why { get; private set; }

        public IEnumerable<(Vector3 From, Vector3 To, Color Color)> Lines
        {
            get
            {
                if (_path == null) yield break;
                var up = new Vector3(0f, 0f, 0.6f);
                for (float s = 0f; s + 3f < _path.Length; s += 3f)
                    yield return (_path.PointAt(s) + up, _path.PointAt(s + 3f) + up, Color.LimeGreen);
            }
        }

        /// <param name="obstacleAt">Metros por la ruta hasta lo que estorba; negativo si no se ve (tras un choque).</param>
        public void Begin(float sTruck, float obstacleAt, bool forced)
        {
            Active = true;
            _forced = forced;
            _obstacleAt = sTruck + (obstacleAt < 0f ? 25f : obstacleAt);
            _begun = Game.GameTime;
            _planned = 0;
            _fails = 0;
            _path = null;
            Why = null;
        }

        public void Stop()
        {
            Active = false;
            _path = null;
        }

        public DetourResult Update(Vehicle truck, float articulation, Fan fan, Occupancy occupancy, Corridor route, PathSweep sweep)
        {
            int now = Game.GameTime;
            if (now - _begun > LimitMs) return DetourResult.Timeout;
            float sTruck = 0f, lateral = 0f;
            if (route != null) sTruck = route.Along(truck.Position, sweep.TruckAt - 30f, sweep.TruckAt + 80f, out lateral);
            var forward = truck.ForwardVector;
            forward.Z = 0f;
            forward.Normalize();
            bool hitsPath = _path != null && sweep.FixedAt < 999f && Near(_path, sweep.FixedPoint);
            if (now - _planned >= PlanMs && (_path == null || hitsPath || now - _planned >= RefreshMs))
            {
                _planned = now;
                var fresh = Plan(occupancy, truck, articulation, fan, forward, route, sTruck, sweep);
                if (fresh != null)
                {
                    _path = fresh;
                    _fails = 0;
                }
                else if (_path == null) _fails++;
            }
            if (_path == null)
            {
                if (_fails >= 2 && (sweep.FixedAt <= NoWayAt || _forced)) return DetourResult.NoWay;
                // Mientras no hay camino, hacia delante y despacio.
                Aim = truck.Position + forward * 15f;
                _speed = 4f;
                return DetourResult.Running;
            }
            float s = _path.Along(truck.Position, out float off);
            // Pasado lo que estorbaba y sin nada fijo cerca, se vuelve a la ruta aunque siga algo desviado: el seguidor lo reincorpora.
            bool clear = sweep.FixedAt > ClearAt;
            bool past = route != null && sTruck >= _obstacleAt + Past && (lateral < Slack || clear && lateral < Rejoin);
            // Nada fijo a la vista y ya encima de la ruta: el rodeo sobra, se vuelve a seguir la línea de la ruta (no la del rodeo).
            if (route != null && sweep.FixedAt >= 999f && lateral < Slack + 1f)
            {
                if (_calmSince == 0) _calmSince = now;
                if (now - _calmSince > 1500) { _calmSince = 0; return DetourResult.Finished; }
            }
            else _calmSince = 0;
            if (past || s >= _path.Length - 3f) return DetourResult.Finished;
            Aim = _path.PointAt(Math.Min(_path.Length, s + Math.Max(20f, 2.2f * _speed)));
            return DetourResult.Running;
        }

        private static bool Near(Corridor path, Vector3 point)
        {
            path.Along(point, out float lateral);
            return lateral < 3f;
        }

        private Vector3? _fenceAt;

        /// <summary>El último punto donde los rayos hallaron un fijo cruzando un rodeo descartado (para marcarlo como ocupado).</summary>
        public Vector3? Fence => _fenceAt;

        // Rayos bajos y medios (centro y a ±1,3 m) a lo largo de los primeros 70 m del rodeo, cada ~3 m.
        private static Vector3? FenceOn(List<Vector3> points, Probe probe, float z)
        {
            float walked = 0f, next = 0f;
            for (int i = 0; i + 1 < points.Count && walked < 70f; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                float length = a.DistanceTo2D(b);
                walked += length;
                if (walked < next || length < 0.5f) continue;
                next = walked + 3f;
                var way = b - a;
                way.Z = 0f;
                way.Normalize();
                var left = new Vector3(-way.Y, way.X, 0f);
                foreach (float side in new[] { 0f })
                    foreach (float height in new[] { 0.5f, 1.1f })
                    {
                        var from = new Vector3(a.X, a.Y, z - probe.Floor + height) + left * side;
                        var to = new Vector3(b.X, b.Y, z - probe.Floor + height) + left * side;
                        var hit = probe.Cast(from, to);
                        if (hit.Blocked && !hit.Moving && !hit.Pushable) return hit.At;
                    }
            }
            return null;
        }

        private Corridor Plan(Occupancy occupancy, Vehicle truck, float articulation, Fan fan, Vector3 forward, Corridor route, float sTruck, PathSweep sweep)
        {
            Why = "sin camino";
            float reach = LocalPlanner.Reach - 5f;
            Vector3 goal;
            if (route != null)
            {
                float aheadOfObstacle = Math.Max(_obstacleAt + 25f, sTruck + 60f);
                float sGoal = Math.Min(route.Length, Math.Min(aheadOfObstacle, sTruck + reach));
                goal = route.PointAt(sGoal) + LeftAt(route, sGoal) * Lane(sweep, sGoal);
            }
            else goal = truck.Position + forward * 70f;
            var slice = Shift(Slice(route, truck.Position), route, sweep);
            Corridor spare = null;
            foreach (float margin in Margins)
            {
                var points = _planner.Find(occupancy, truck.Position, forward, goal, slice, margin);
                if (points == null || points.Count < 2) continue;
                if (!TrailerModel.Feasible(points, fan.TrailerLength, occupancy.Near, articulation, out string why))
                {
                    Why = why;
                    continue;
                }
                // Los rayos recorren el propio rodeo antes de tomarlo: si lo cruza una valla u otro objeto fijo, se descarta.
                var fence = FenceOn(points, sweep.Probe, truck.Position.Z);
                if (fence != null)
                {
                    Why = "valla en el rodeo";
                    if (_fenceAt == null || _fenceAt.Value.DistanceTo2D(fence.Value) > 1f) _fenceAt = fence;
                    // Si ninguno sale limpio, se usa el primero igualmente (parar del todo es peor que rozar un objeto bajo).
                    if (spare == null) spare = new Corridor("rodeo", points);
                    continue;
                }
                Why = null;
                _speed = margin >= 3f ? Fast : Slow;
                return new Corridor("rodeo", points);
            }
            if (spare != null)
            {
                Why = null;
                _speed = Slow;
                return spare;
            }
            return null;
        }

        // El carril por el que va: el que ya lleva o, si va por el eje, el derecho (se conduce por la derecha).
        private const float RightLane = -1.9f;

        // Los muros y vallas laterales (SideClear) mandan: si hay un muro a la derecha el carril del rodeo se corre a la izquierda, y al revés.
        // Antes se fijaba siempre 1,9 m a la derecha y el rodeo se metía entre los muros de las salidas de autovía.
        private float Lane(PathSweep sweep, float s) =>
            Math.Max(-3.4f, Math.Min(2.6f, (Math.Abs(sweep.Offset) < 1.5f ? RightLane : sweep.Offset) - (SideAt?.Invoke(s) ?? 0f)));

        /// <summary>Lo que piden los muros laterales (derecha positivo) alrededor de un punto de la ruta; lo da el árbitro.</summary>
        public System.Func<float, float> SideAt { get; set; }

        private static Vector3 LeftAt(Corridor route, float s)
        {
            var way = route.PointAt(s + 2f) - route.PointAt(s);
            way.Z = 0f;
            if (way.LengthSquared() < 0.01f) return Vector3.Zero;
            way.Normalize();
            return new Vector3(-way.Y, way.X, 0f);
        }

        // La ruta corrida de lado, para que el rodeo se mantenga en el carril y no vuelva al eje.
        private Corridor Shift(Corridor route, Corridor whole, PathSweep sweep)
        {
            if (route == null) return null;
            var points = new List<Vector3>();
            for (int i = 0; i < route.Line.Count; i++)
            {
                var way = route.Line[Math.Min(i + 1, route.Line.Count - 1)] - route.Line[Math.Max(i - 1, 0)];
                way.Z = 0f;
                if (way.LengthSquared() > 0.01f) way.Normalize();
                // Cada punto con lo que hay a su lado: el rodeo se reorienta antes de llegar al muro, no al pasar por él.
                float s = whole.Along(route.Line[i], out float _);
                points.Add(route.Line[i] + new Vector3(-way.Y, way.X, 0f) * Lane(sweep, s));
            }
            return new Corridor("carril", points);
        }

        // Solo el tramo de ruta cercano: la rejilla no ve más allá.
        private static Corridor Slice(Corridor route, Vector3 at)
        {
            if (route == null) return null;
            var line = route.Line;
            int near = 0;
            float best = float.MaxValue;
            for (int i = 0; i < line.Count; i++)
            {
                float d = line[i].DistanceTo2D(at);
                if (d >= best) continue;
                best = d;
                near = i;
            }
            int a = near, b = near;
            while (a > 0 && line[a - 1].DistanceTo2D(at) < Window) a--;
            while (b < line.Count - 1 && line[b + 1].DistanceTo2D(at) < Window) b++;
            if (a > 0) a--;
            if (b < line.Count - 1) b++;
            if (b <= a) return null;
            var points = new List<Vector3>();
            for (int i = a; i <= b; i++) points.Add(line[i]);
            return new Corridor("tramo", points);
        }
    }
}
