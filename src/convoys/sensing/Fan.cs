using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// La vista de 360° del conjunto: 20 rayos de 100 m en cuatro tandas y los costados del remolque. No decide:
    /// solo apunta lo que ve en el mapa de ocupación para el planificador y el modelo del remolque.
    /// </summary>
    internal sealed class Fan
    {
        private const float Reach = 100f, Sideways = 3f;
        private static readonly float[] Angles = { 0f, 1.5f, -1.5f, 3f, -3f, 6f, -6f, 12f, -12f, 25f, -25f, 45f, -45f, 70f, -70f, 90f, -90f, 135f, -135f, 180f };

        private struct Ray
        {
            public Vector3 From, To;
            public bool Hit, Moving, Pushable;
        }

        private readonly Probe _probe;
        private readonly Vehicle _truck, _trailer;
        private readonly float _nose, _trailerLength;
        private readonly Ray[] _far = new Ray[Angles.Length];
        private readonly Ray[] _sides = new Ray[4];
        private int _tick;

        public Fan(Probe probe, Vehicle truck, Vehicle trailer)
        {
            _probe = probe;
            _truck = truck;
            _trailer = trailer;
            _nose = Half(truck);
            _trailerLength = trailer != null ? Half(trailer) * 2f : 0f;
        }

        /// <summary>Largo del conjunto camión más remolque.</summary>
        public float Length => _nose * 2f + _trailerLength;

        public float Nose => _nose;

        public float TrailerLength => _trailerLength;

        /// <summary>Largo detrás del centro del conjunto, hasta la trasera.</summary>
        public float Tail => _trailer != null ? _trailerLength / 2f : _nose;

        public IEnumerable<(Vector3 From, Vector3 To, Color Color)> Rays()
        {
            foreach (var ray in _far) if (ray.From != Vector3.Zero) yield return (ray.From, ray.To, ray.Hit ? Color.Orange : Color.Gray);
            foreach (var ray in _sides) if (ray.From != Vector3.Zero) yield return (ray.From, ray.To, ray.Hit ? Color.Magenta : Color.DimGray);
        }

        /// <summary>Puntos donde los rayos han dado con algo quieto que no se atropella.</summary>
        public IEnumerable<Vector3> Hits()
        {
            foreach (var ray in _far) if (ray.Hit && !ray.Moving && !ray.Pushable) yield return ray.To;
            foreach (var ray in _sides) if (ray.Hit && !ray.Moving && !ray.Pushable) yield return ray.To;
        }

        public void Scan()
        {
            var forward = _truck.ForwardVector;
            forward.Z = 0f;
            forward.Normalize();
            var origin = _truck.Position + forward * (_nose + 0.5f) + new Vector3(0f, 0f, _probe.Lift(0.8f));
            for (int i = _tick % 4; i < _far.Length; i += 4) Cast(ref _far[i], origin, forward, Angles[i], Reach);
            if (_tick++ % 2 == 0) Sides(forward);
        }

        // Los costados del remolque, que los rayos de delante no ven.
        private void Sides(Vector3 forward)
        {
            var body = _trailer != null && _trailer.Exists() ? _trailer : _truck;
            var way = body.ForwardVector;
            way.Z = 0f;
            way.Normalize();
            float half = Math.Max(1f, (_trailer != null ? _trailerLength : _nose * 2f) / 2f - 1f);
            var lift = new Vector3(0f, 0f, _probe.Lift(0.8f) + (_truck.Position.Z - body.Position.Z) * 0f);
            int n = 0;
            foreach (float end in new[] { half, -half })
                foreach (int side in new[] { -1, 1 })
                    Cast(ref _sides[n++], body.Position + way * end + lift, way, 90f * side, Sideways);
        }

        private void Cast(ref Ray ray, Vector3 from, Vector3 forward, float angle, float length)
        {
            double a = angle * Math.PI / 180.0;
            var way = new Vector3((float)(forward.X * Math.Cos(a) - forward.Y * Math.Sin(a)),
                (float)(forward.X * Math.Sin(a) + forward.Y * Math.Cos(a)), 0f);
            var to = from + way * length;
            var hit = _probe.Cast(from, to);
            // Sin presupuesto de rayos se conserva la lectura anterior.
            if (hit.Skipped) return;
            ray.From = from;
            ray.Hit = hit.Blocked;
            ray.Moving = hit.Moving;
            ray.Pushable = hit.Pushable;
            ray.To = hit.Blocked ? hit.At : to;
        }

        private static float Half(Vehicle vehicle)
        {
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, vehicle.Model.Hash, min, max);
            return (max.GetResult<Vector3>().Y - min.GetResult<Vector3>().Y) / 2f;
        }
    }
}
