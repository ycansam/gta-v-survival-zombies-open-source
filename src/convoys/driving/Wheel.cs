using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Conduce el camión "a mano" en maniobras: la velocidad se pone en cada llamada y el giro se aplica alrededor del eje
    /// trasero según lo que el camión ha avanzado de verdad. Sin tareas del juego de por medio.
    /// </summary>
    internal sealed class Wheel
    {
        private const float Speed = 3f, Accel = 3.5f, MaxDt = 0.2f;
        private const int StuckMs = 1500;

        private readonly Vehicle _truck;
        private readonly float _wheelbase, _axleBehind;
        private float _v;
        private int _lastMs, _stuckSince;
        private Vector3 _lastAxle;
        private bool _have;

        public Wheel(Vehicle truck, float wheelbase, float axleBehind)
        {
            _truck = truck;
            _wheelbase = wheelbase;
            _axleBehind = axleBehind;
        }

        public float Velocity => _v;

        /// <summary>Va a una velocidad pedida y no avanza: algo lo frena.</summary>
        public bool Stuck { get; private set; }

        /// <summary>Una llamada; devuelve los metros recorridos con signo.</summary>
        public float Drive(int dir, float steer)
        {
            int now = Game.GameTime;
            float dt = _have ? Math.Min(MaxDt, (now - _lastMs) / 1000f) : 0f;
            float want = dir * Speed;
            float step = Accel * dt;
            // Al cambiar de marcha pasa por cero.
            if (Math.Sign(want) != Math.Sign(_v) && Math.Abs(_v) > 0.05f) want = 0f;
            _v += Math.Max(-step, Math.Min(step, want - _v));
            var forward = _truck.ForwardVector;
            forward.Z = 0f;
            forward.Normalize();
            var axle = _truck.Position - forward * _axleBehind;
            // Lo recorrido de verdad desde la llamada anterior, que puede ser mucho más lento que un frame.
            float moved = _have ? Vector3.Dot(axle - _lastAxle, forward) : 0f;
            Turn(moved * (float)Math.Tan(steer) / _wheelbase, axle);
            Function.Call(Hash.SET_VEHICLE_FORWARD_SPEED, _truck, _v);
            Function.Call(Hash.SET_VEHICLE_BRAKE_LIGHTS, _truck, dir < 0 || Math.Abs(_v) < 0.3f);
            Watch(now, dt, moved);
            _lastAxle = axle;
            _lastMs = now;
            _have = true;
            return moved;
        }

        /// <summary>Quieto.</summary>
        public void Stop()
        {
            _v = 0f;
            _have = false;
            Stuck = false;
            _stuckSince = 0;
            Function.Call(Hash.SET_VEHICLE_FORWARD_SPEED, _truck, 0f);
        }

        // Pide velocidad y no avanza durante un rato.
        private void Watch(int now, float dt, float moved)
        {
            if (Math.Abs(_v) > 1f && dt > 0f && Math.Abs(moved) < 0.15f * Math.Abs(_v) * dt)
            {
                if (_stuckSince == 0) _stuckSince = now;
                Stuck = now - _stuckSince > StuckMs;
            }
            else
            {
                _stuckSince = 0;
                Stuck = false;
            }
        }

        // Gira el rumbo alrededor del eje trasero, que no se mueve.
        private void Turn(float angle, Vector3 axle)
        {
            if (Math.Abs(angle) < 1e-5f) return;
            var forward = _truck.ForwardVector;
            float theta = (float)Math.Atan2(forward.Y, forward.X) + angle;
            _truck.Heading = theta * 180f / (float)Math.PI - 90f;
            _truck.PositionNoOffset = new Vector3(axle.X + (float)Math.Cos(theta) * _axleBehind,
                axle.Y + (float)Math.Sin(theta) * _axleBehind, _truck.Position.Z);
        }
    }
}
