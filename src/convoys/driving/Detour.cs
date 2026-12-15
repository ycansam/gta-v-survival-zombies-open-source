using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Rodeo planificado: traza un camino en la rejilla, comprueba que el remolque lo hace y lo sigue.
    /// Si no hay camino viable no hace nada y manda el buscador de huecos (Pilot).
    /// </summary>
    internal sealed class Detour
    {
        private const float Trigger = 95f, Goal = 100f, Cruise = 9f, Tight = 5f, Near = 14f, Window = 170f;
        private const int Straight = 16777216, PlanMs = 800, ClearMs = 1500, LimitMs = 20000, CoolMs = 1500;
        private static readonly float[] Margins = { 2.0f, 3.0f };

        private readonly LocalPlanner _planner = new LocalPlanner();
        private Corridor _path;
        private Vector3 _aim;
        private float _speed;
        private int _until, _next, _cool, _forcedUntil, _clearSince;

        public bool Busy => _path != null;

        /// <summary>Último motivo por el que no se pudo planear.</summary>
        public string Why { get; private set; }

        public Vector3 Aim => _aim;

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

        /// <returns>Verdadero cuando acaba de rodear y toca volver a la ruta.</returns>
        public bool Update(Ped driver, Vehicle truck, Fan fan, Occupancy occupancy, Corridor route, Vector3 aim)
        {
            int now = Game.GameTime;
            if (Busy && now > _until)
            {
                Why = "se agotó el tiempo";
                _path = null;
                _cool = now + CoolMs;
                return true;
            }
            if (now < _next) return false;
            if (!Busy && (now < _cool || fan.FreeAhead > Trigger && now >= _forcedUntil || fan.MovingAhead)) return false;
            _next = now + PlanMs;
            var forward = truck.ForwardVector;
            forward.Z = 0f;
            forward.Normalize();
            var goal = route != null ? route.PointAt(System.Math.Min(route.Length, route.Along(truck.Position, out _) + Goal))
                : truck.Position + forward * Goal;
            // Terminado el rodeo: despejado delante un rato y nada cerca del conjunto.
            if (Busy && fan.FreeAhead > Trigger && !occupancy.Near(truck.Position, fan.Length * 0.5f + 3f))
            {
                if (_clearSince == 0) _clearSince = now;
                if (now - _clearSince > ClearMs)
                {
                    _path = null;
                    _clearSince = 0;
                    _cool = now + CoolMs;
                    return true;
                }
            }
            else _clearSince = 0;
            var fresh = Plan(occupancy, truck, fan, forward, goal, Slice(route, truck.Position));
            if (fresh != null)
            {
                if (!Busy) _until = now + LimitMs;
                _path = fresh;
            }
            else if (!Busy) return false;
            float s = _path.Along(truck.Position, out float lateral);
            if (lateral > 12f || s >= _path.Length - 3f)
            {
                _path = null;
                _cool = now + CoolMs;
                return true;
            }
            // Despacio junto a lo que estorba; con vía libre, a buen ritmo.
            float speed = occupancy.Near(truck.Position, Near) ? Tight : Cruise;
            var point = _path.PointAt(System.Math.Min(_path.Length, s + 10f + 1.3f * speed));
            if (point.DistanceTo2D(_aim) > 2.5f || speed != _speed)
            {
                _aim = point;
                _speed = speed;
                Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, driver, truck, point.X, point.Y, point.Z,
                    speed, 0, truck.Model.Hash, Straight, 2f, 100f);
            }
            return false;
        }

        public void Stop() => _path = null;

        // Solo el tramo de ruta cercano: la rejilla no ve más allá y recorrerla entera sale caro.
        private static Corridor Slice(Corridor route, Vector3 at)
        {
            if (route == null) return null;
            var line = route.Line;
            int near = 0;
            float best = float.MaxValue;
            for (int i = 0; i < line.Count; i++)
            {
                float d = line[i].DistanceTo2D(at);
                if (d < best)
                {
                    best = d;
                    near = i;
                }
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

        /// <summary>Tras un choque se planea aunque no se vea nada delante.</summary>
        public void Force(int ms)
        {
            _forcedUntil = Game.GameTime + ms;
            _cool = 0;
            _next = 0;
        }

        private Corridor Plan(Occupancy occupancy, Vehicle truck, Fan fan, Vector3 forward, Vector3 goal, Corridor route)
        {
            Why = "sin camino";
            foreach (float margin in Margins)
            {
                var points = _planner.Find(occupancy, truck.Position, forward, goal, route, margin);
                if (points == null || points.Count < 2) continue;
                if (!TrailerModel.Feasible(points, fan.TrailerLength, occupancy.Near, out string why))
                {
                    Why = why;
                    continue;
                }
                Why = null;
                return new Corridor("rodeo", points);
            }
            return null;
        }
    }
}
