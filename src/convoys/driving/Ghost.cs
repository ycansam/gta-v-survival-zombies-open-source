using System;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Último recurso de un atasco: el camión y su remolque atraviesan lo que estorba "a lo mágico", sin teletransportarse.
    /// Sin colisiones y a mano, fotograma a fotograma, pegados al suelo y siguiendo la ruta; las colisiones vuelven
    /// cuando todo el conjunto está sobre suelo libre.
    /// </summary>
    internal sealed class Ghost
    {
        private const float Speed = 4f, TurnRate = 0.7f, MinMeters = 6f, Tolerance = 0.5f;
        private const int CheckMs = 150, SafeChecks = 3, MaxMs = 25000;

        private readonly Vehicle _truck, _trailer;
        private readonly float _floor, _trailerFloor, _axleBehind, _half, _rear, _front, _trailerLength, _trailerHalf;
        private float _theta, _psi, _moved, _hitchBack, _link;
        private int _started, _checkAt, _safe;
        private Vector3 _pos;

        public Ghost(Vehicle truck, Vehicle trailer, Probe probe)
        {
            _truck = truck;
            _trailer = trailer;
            _floor = probe.Floor;
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, truck.Model.Hash, min, max);
            var lo = min.GetResult<Vector3>();
            var hi = max.GetResult<Vector3>();
            _axleBehind = Math.Max(0.5f, -lo.Y - 1f);
            _half = (hi.X - lo.X) / 2f;
            _rear = -lo.Y;
            _front = hi.Y;
            if (trailer == null) return;
            Function.Call(Hash.GET_MODEL_DIMENSIONS, trailer.Model.Hash, min, max);
            lo = min.GetResult<Vector3>();
            hi = max.GetResult<Vector3>();
            _trailerFloor = -lo.Z;
            _trailerLength = hi.Y - lo.Y;
            _trailerHalf = (hi.X - lo.X) / 2f;
        }

        public bool Active { get; private set; }

        /// <summary>Ya está sobre suelo libre: se puede devolver el mando.</summary>
        public bool Done { get; private set; }

        public void Begin()
        {
            Active = true;
            Done = false;
            _started = Game.GameTime;
            _moved = 0f;
            _safe = 0;
            _checkAt = 0;
            _pos = _truck.Position;
            var forward = _truck.ForwardVector;
            _theta = (float)Math.Atan2(forward.Y, forward.X);
            _psi = _theta;
            float offset = 0f;
            if (_trailer != null && _trailer.Exists())
            {
                _psi = (float)Math.Atan2(_trailer.ForwardVector.Y, _trailer.ForwardVector.X);
                var rel = _trailer.Position - _truck.Position;
                offset = rel.X * forward.X + rel.Y * forward.Y;
            }
            // Distancia del enganche (eje trasero del camión) al centro del remolque.
            _hitchBack = Math.Max(2f, -_axleBehind - offset);
            _link = Math.Max(3f, _hitchBack);
            Solid(false);
        }

        /// <summary>Un fotograma: avanza hacia la ruta, pegado al suelo.</summary>
        public void Step(Corridor route)
        {
            if (!Active || Done || route == null) return;
            float dt = Math.Min(0.1f, Game.LastFrameTime);
            float s = route.Along(_pos, out _);
            var aim = route.PointAt(s + 18f);
            float want = (float)Math.Atan2(aim.Y - _pos.Y, aim.X - _pos.X);
            float turn = Math.Max(-TurnRate * dt, Math.Min(TurnRate * dt, TurnPlanner.Wrap(want - _theta)));
            _theta += turn;
            float step = Speed * dt;
            _pos.X += (float)Math.Cos(_theta) * step;
            _pos.Y += (float)Math.Sin(_theta) * step;
            _pos.Z = Ground(_pos, _pos.Z - _floor) + _floor;
            _moved += step;
            // Solo el camión va a mano; el remolque sigue sin colisión, arrastrado por su enganche real.
            Place(_truck, _pos, _theta);
            if (_trailer != null && _trailer.Exists()) _psi = (float)Math.Atan2(_trailer.ForwardVector.Y, _trailer.ForwardVector.X);
            Check();
        }

        public void End()
        {
            if (!Active) return;
            Active = false;
            Solid(true);
            if (!_truck.Exists()) return;
            _truck.Velocity = Vector3.Zero;
            Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, _truck, 5f);
        }

        private void Solid(bool on)
        {
            foreach (var v in new[] { _truck, _trailer })
            {
                if (v == null || !v.Exists()) continue;
                v.IsCollisionEnabled = on;
                if (v == _truck) v.IsPositionFrozen = !on;
            }
        }

        private static void Place(Vehicle v, Vector3 at, float theta)
        {
            v.PositionNoOffset = at;
            v.Rotation = new Vector3(0f, 0f, theta * 180f / (float)Math.PI - 90f);
        }

        private float Ground(Vector3 at, float fallback)
        {
            var z = new OutputArgument();
            return Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z + 3f, z, false) ? z.GetResult<float>() : fallback;
        }

        // Cada poco, si todo el conjunto está sobre suelo llano y libre, se acaba (o si ya ha pasado demasiado tiempo).
        private void Check()
        {
            int now = Game.GameTime;
            if (now - _started > MaxMs) { Done = true; return; }
            if (now < _checkAt || _moved < MinMeters) return;
            _checkAt = now + CheckMs;
            _safe = Free() ? _safe + 1 : 0;
            if (_safe >= SafeChecks) Done = true;
        }

        private bool Free()
        {
            float g = _pos.Z - _floor;
            return Box(_pos, _theta, -_rear, _front, _half, g)
                && (_trailer == null || !_trailer.Exists() || Box(_trailer.Position, _psi, -_trailerLength / 2f, _trailerLength / 2f, _trailerHalf, g));
        }

        private bool Box(Vector3 at, float angle, float from, float to, float half, float g)
        {
            float c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            for (float u = from; u <= to + 0.01f; u += Math.Max(1.5f, (to - from) / 4f))
                for (float v = -half; v <= half + 0.01f; v += half)
                {
                    float x = at.X + c * u - s * v, y = at.Y + s * u + c * v;
                    var hit = World.Raycast(new Vector3(x, y, g + 3f), new Vector3(x, y, g - 3f), (IntersectFlags)(1 | 2 | 16), _truck);
                    if (!hit.DidHit) return false;
                    var entity = hit.HitEntity;
                    if (entity != null && (entity.Handle == _truck.Handle || _trailer != null && entity.Handle == _trailer.Handle)) continue;
                    if (Math.Abs(hit.HitPosition.Z - g) > Tolerance) return false;
                }
            return true;
        }
    }
}
