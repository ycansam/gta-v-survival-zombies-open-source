using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// La vista del camión: abanico de unos 270° desde el morro y los lados del conjunto. Lo cercano se mira
    /// en cada tick; lo lejano, en tres tandas.
    /// </summary>
    internal sealed class Fan
    {
        private const float Cone = 15f, Lane = 3.2f, Clearance = 1f;
        private static readonly float[] NearAngles = { 0f, 10f, -10f, 25f, -25f, 45f, -45f, 70f, -70f };
        private static readonly float[] FarAngles = { 0f, 1.5f, -1.5f, 3f, -3f, 6f, -6f, 12f, -12f, 25f, -25f, 45f, -45f, 70f, -70f, 90f, -90f, 135f, -135f, 180f };

        private struct Ray
        {
            public Vector3 From, To;
            public float Free, Length, Angle;
            public bool Hit, Moving, Pushable;
            public Entity Entity;
        }

        private readonly Probe _probe;
        private readonly Vehicle _truck, _trailer;
        private readonly float _length, _nose, _trailerLength;
        private readonly Ray[] _near = new Ray[NearAngles.Length];
        private readonly Ray[] _far = new Ray[FarAngles.Length];
        private readonly Ray[] _sides = new Ray[6];
        private readonly Ray[] _low = new Ray[5];
        private int _tick;

        public Fan(Probe probe, Vehicle truck, Vehicle trailer)
        {
            _probe = probe;
            _truck = truck;
            _trailer = trailer;
            _nose = Half(truck);
            _trailerLength = trailer != null ? Half(trailer) * 2f : 0f;
            _length = _nose * 2f + _trailerLength;
        }

        /// <summary>Largo del conjunto camión más remolque.</summary>
        public float Length => _length;

        public float Nose => _nose;

        public float TrailerLength => _trailerLength;

        /// <summary>Puntos donde los rayos han dado con algo quieto.</summary>
        public IEnumerable<Vector3> Hits()
        {
            foreach (var ray in _low) if (ray.Hit && !ray.Moving && !ray.Pushable) yield return ray.To;
            foreach (var ray in _near) if (ray.Hit && !ray.Moving && !ray.Pushable) yield return ray.To;
            foreach (var ray in _far) if (ray.Hit && !ray.Moving && !ray.Pushable) yield return ray.To;
            foreach (var ray in _sides) if (ray.Hit && !ray.Moving && !ray.Pushable) yield return ray.To;
        }

        /// <summary>Hasta dónde mira de frente a esta velocidad.</summary>
        public float Reach => 100f;

        /// <summary>La carretera que sigue: lo que queda lejos de ella (relieve, edificios) no la corta.</summary>
        public UltimoRefugio.Scenario.Corridor Road { get; set; }

        /// <summary>Metros libres delante, en el carril del camión.</summary>
        public float FreeAhead { get; private set; } = 100f;

        /// <summary>Distancia a lo empujable más cercano en el carril; 999 si no hay.</summary>
        public float PushDistance { get; private set; } = 999f;

        public Entity PushEntity { get; private set; }

        /// <summary>Algo que se mueve delante, en el carril.</summary>
        public bool MovingAhead { get; private set; }

        /// <summary>Lado con más sitio: −1 izquierda, +1 derecha.</summary>
        public int ClearestSide { get; private set; }

        public IEnumerable<(Vector3 From, Vector3 To, Color Color)> Rays()
        {
            foreach (var ray in _low) yield return (ray.From, ray.To, ray.Hit ? Color.Yellow : Color.Khaki);
            foreach (var ray in _near) yield return (ray.From, ray.To, ray.Hit ? Color.Red : Color.White);
            foreach (var ray in _far) yield return (ray.From, ray.To, ray.Hit ? Color.Orange : Color.Gray);
            foreach (var ray in _sides) yield return (ray.From, ray.To, ray.Hit ? Color.Magenta : Color.DimGray);
        }

        public void Scan()
        {
            float speed = _truck.Speed;
            // Con la frenada a 2,5 m/s² y el conjunto detrás, cuanto más rápido más lejos.
            float near = Math.Max(12f, Math.Min(30f, 8f + 1.5f * speed));
            var forward = Flat(_truck.ForwardVector);
            var origin = _truck.Position + forward * (_nose + 0.5f) + new Vector3(0f, 0f, Clearance);
            for (int i = 0; i < _near.Length; i++) Cast(ref _near[i], origin, forward, NearAngles[i], near);
            var low = _truck.Position + forward * (_nose + 0.5f) + new Vector3(0f, 0f, _probe.Lift(0.8f));
            for (int i = _tick % 3; i < _far.Length; i += 3) Cast(ref _far[i], low, forward, FarAngles[i], Reach);
            Low(forward, near);
            if (_tick++ % 2 == 0) Sides(forward);
            Summarize();
        }

        // Rayos a la altura del parachoques: una piedra baja pasa por debajo de los de arriba.
        private void Low(Vector3 forward, float length)
        {
            var right = new Vector3(forward.Y, -forward.X, 0f);
            var origin = _truck.Position + forward * (_nose + 0.5f) + new Vector3(0f, 0f, _probe.Lift(0.5f));
            length = Math.Max(length, 60f);
            float rise = _truck.ForwardVector.Z * length;
            float[] offsets = { -1.1f, 0f, 1.1f };
            for (int i = 0; i < 3; i++) Cast(ref _low[i], origin + right * offsets[i], forward, 0f, length, rise);
            Cast(ref _low[3], origin, forward, 12f, length, rise);
            Cast(ref _low[4], origin, forward, -12f, length, rise);
        }

        private void Sides(Vector3 forward)
        {
            int n = 0;
            foreach (int side in new[] { -1, 1 })
            {
                Cast(ref _sides[n++], _truck.Position + new Vector3(0f, 0f, Clearance), forward, 90f * side, 8f);
                var middle = _trailer != null ? _trailer.Position : _truck.Position - forward * 4f;
                Cast(ref _sides[n++], middle + new Vector3(0f, 0f, Clearance), forward, 90f * side, 8f);
                Cast(ref _sides[n++], _truck.Position - forward * 3f + new Vector3(0f, 0f, Clearance), forward, 135f * side, 10f);
            }
        }

        private void Cast(ref Ray ray, Vector3 from, Vector3 forward, float angle, float length, float rise = 0f)
        {
            double a = angle * Math.PI / 180.0;
            var way = new Vector3((float)(forward.X * Math.Cos(a) - forward.Y * Math.Sin(a)),
                (float)(forward.X * Math.Sin(a) + forward.Y * Math.Cos(a)), 0f);
            var to = from + way * length + new Vector3(0f, 0f, rise);
            var hit = _probe.Cast(from, to);
            // Sin presupuesto de rayos se conserva la lectura anterior.
            if (hit.Skipped) return;
            ray.From = from;
            ray.Angle = angle;
            ray.Length = length;
            ray.Hit = hit.Blocked;
            ray.Moving = hit.Moving;
            ray.Pushable = hit.Pushable;
            ray.Entity = hit.Pushable ? hit.Entity : null;
            ray.To = hit.Blocked ? hit.At : to;
            ray.Free = hit.Blocked ? from.DistanceTo2D(hit.At) : length;
        }

        private void Summarize()
        {
            float free = Reach, push = 999f;
            Entity pushed = null;
            bool moving = false;
            float left = 0f, right = 0f;
            foreach (var ray in Both())
            {
                if (ray.Length <= 0f) continue;
                double a = ray.Angle * Math.PI / 180.0;
                // Solo cuenta lo que cae dentro del ancho del camión.
                bool inLane = Math.Abs(Math.Sin(a) * ray.Free) < Lane;
                // Lo lejano que cae fuera de la carretera (una ladera en la curva) no la corta.
                if (ray.Hit && ray.Free > 45f && Road != null)
                {
                    Road.Along(ray.To, out float off);
                    if (off > 6f) continue;
                }
                if (Math.Abs(ray.Angle) <= Cone && ray.Hit && inLane && ray.Pushable)
                {
                    if (ray.Free < push)
                    {
                        push = ray.Free;
                        pushed = ray.Entity;
                    }
                }
                else if (Math.Abs(ray.Angle) <= Cone && ray.Hit && inLane && ray.Free < free)
                {
                    free = ray.Free;
                    moving = ray.Moving;
                }
                if (ray.Angle < 0f && ray.Angle > -100f) left += ray.Free;
                else if (ray.Angle > 0f && ray.Angle < 100f) right += ray.Free;
            }
            FreeAhead = free;
            PushDistance = push;
            PushEntity = pushed;
            MovingAhead = moving;
            ClearestSide = left > right ? -1 : 1;
        }

        private IEnumerable<Ray> Both()
        {
            foreach (var ray in _low) yield return ray;
            foreach (var ray in _near) yield return ray;
            foreach (var ray in _far) yield return ray;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.Z = 0f;
            v.Normalize();
            return v;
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
