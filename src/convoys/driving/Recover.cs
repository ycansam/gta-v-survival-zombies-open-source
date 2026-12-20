using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Convoys
{
    internal enum RecoverResult { Running, Done, Skipped, GiveUp }

    /// <summary>
    /// Atasco real: lo detecta (pedía avanzar y no avanza, o se frena en seco con vía libre), mira detrás,
    /// retrocede unos metros en recto y devuelve el mando para rodear lo que tocó.
    /// </summary>
    internal sealed class Recover
    {
        private const float Asked = 4f, Still = 0.5f, Back = 8f, Folding = 25f, RearNeeded = 5f, RearStop = 3f, RearLook = 12f;
        private const int StillMs = 1500, DropMs = 800, GraceMs = 2000, CoolMs = 5000, ReverseMs = 6000, WindowMs = 60000, GoodMs = 15000;
        private const IntersectFlags Solid = (IntersectFlags)(1 | 2 | 16);

        private readonly Vehicle _truck, _trailer;
        private readonly Probe _probe;
        private readonly float _nose, _tail;
        private int _armedAt = Game.GameTime + GraceMs;
        private readonly List<int> _tries = new List<int>();
        private int _fastAt, _stillSince, _cool, _goodSince, _began;
        private Vector3 _from;

        public Recover(Vehicle truck, Vehicle trailer, Probe probe, float nose, float tail)
        {
            _truck = truck;
            _trailer = trailer;
            _probe = probe;
            _nose = nose;
            _tail = tail;
        }

        public bool Active { get; private set; }

        /// <summary>Dónde chocó, para apuntarlo como ocupado.</summary>
        public Vector3 Contact { get; private set; }

        public int Tries => _tries.Count;

        /// <summary>Hay que dar escolta atrás: lo que va detrás del remolque y a cuánto.</summary>
        public bool Needed(float commanded, float speed, float fixedAt)
        {
            int now = Game.GameTime;
            if (speed >= Asked) _fastAt = now;
            if (speed > Asked)
            {
                if (_goodSince == 0) _goodSince = now;
                if (now - _goodSince > GoodMs) _tries.Clear();
            }
            else _goodSince = 0;
            if (now < _armedAt || now < _cool || Active) return false;
            if (commanded >= Asked && speed < Still)
            {
                if (_stillSince == 0) _stillSince = now;
                if (now - _stillSince >= StillMs) return true;
            }
            else _stillSince = 0;
            return _fastAt != 0 && now - _fastAt <= DropMs && speed < 1f && fixedAt > 10f && commanded >= Asked;
        }

        public RecoverResult Begin(Orders orders, Escort escort)
        {
            int now = Game.GameTime;
            _cool = now + CoolMs;
            _stillSince = 0;
            _tries.RemoveAll(t => now - t > WindowMs);
            _tries.Add(now);
            if (_tries.Count > 3) return RecoverResult.GiveUp;
            var forward = _truck.ForwardVector;
            forward.Z = 0f;
            forward.Normalize();
            Contact = _truck.Position + forward * (_nose + 2f);
            // Sin sitio detrás no se retrocede: se rodea desde donde está.
            if (RearFree() < RearNeeded) return RecoverResult.Skipped;
            if (escort.Position is Vector3 car && car.DistanceTo(Rear()) < 25f) escort.Back();
            _from = _truck.Position;
            _began = now;
            Active = true;
            orders.Reverse(ReverseMs);
            return RecoverResult.Running;
        }

        public RecoverResult Update(Orders orders)
        {
            if (!Active) return RecoverResult.Done;
            bool folded = _trailer != null && Math.Abs(Folded()) >= Folding;
            if (_truck.Position.DistanceTo2D(_from) >= Back || folded || RearFree() < RearStop || Game.GameTime - _began > ReverseMs)
            {
                Active = false;
                orders.Brake(500);
                return RecoverResult.Done;
            }
            return RecoverResult.Running;
        }

        public void Cancel() => Active = false;

        /// <summary>No hay atasco mientras dure esto: arranca de una parada o da una vuelta.</summary>
        public void Pause(int ms) => _armedAt = Math.Max(_armedAt, Game.GameTime + ms);

        private float Folded()
        {
            var a = _truck.ForwardVector;
            var b = _trailer.ForwardVector;
            return (float)(Math.Atan2(a.X * b.Y - a.Y * b.X, a.X * b.X + a.Y * b.Y) * 180.0 / Math.PI);
        }

        private Vector3 Rear()
        {
            var back = _trailer != null && _trailer.Exists() ? _trailer : _truck;
            var way = back.ForwardVector;
            way.Z = 0f;
            way.Normalize();
            return back.Position - way * (_tail + 0.5f) + new Vector3(0f, 0f, _probe.Lift(0.6f) + (_truck.Position.Z - back.Position.Z));
        }

        // Lo más cerca que hay algo detrás del conjunto, en tres líneas.
        private float RearFree()
        {
            var back = _trailer != null && _trailer.Exists() ? _trailer : _truck;
            var way = back.ForwardVector;
            way.Z = 0f;
            way.Normalize();
            var right = new Vector3(way.Y, -way.X, 0f);
            var origin = Rear();
            float free = RearLook;
            foreach (float side in new[] { -1.2f, 0f, 1.2f })
            {
                var from = origin + right * side;
                var hit = World.Raycast(from, from - way * RearLook, Solid, back);
                if (hit.DidHit && hit.SurfaceNormal.Z <= 0.8f) free = Math.Min(free, from.DistanceTo2D(hit.HitPosition));
            }
            return free;
        }
    }
}
