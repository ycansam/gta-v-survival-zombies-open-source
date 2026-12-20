using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// La vista que decide: barre el pasillo de la propia carretera (no la recta del morro) hasta 100 m con
    /// tres rayos bajos y uno alto por tramo de 10 m, y mide la curvatura de lo que viene.
    /// </summary>
    internal sealed class PathSweep
    {
        // 11 rayos bajos cada 0,35 m (postes, troncos, conos) y 3 altos por tramo: detectan lo fino que antes pasaba entre rayos.
        private const int Segments = 10, LowRays = 15, PerSegment = LowRays + 10;
        private const float Step = 10f, Spacing = 0.35f, Low = 0.3f, Mid = 0.9f, High = 1.5f;
        // Además de los 15 bajos (±2,45 m, el ancho del camión con margen): 5 a media altura (vallas, carteles) y 5 altos (ramas, cables).
        private static readonly float[] ExtraOffsets = { -2f, -1f, 0f, 1f, 2f, -2f, -1f, 0f, 1f, 2f };

        private struct Ray
        {
            public Vector3 From, To, At;
            public int Kind; // 0 libre, 1 fijo, 2 móvil, 3 empujable (se atropella)
            public float Along, Speed;
            public Entity Entity;
        }

        private readonly Probe _probe;
        private readonly Vehicle _truck;
        private readonly float _nose;
        private readonly Ray[] _rays = new Ray[Segments * PerSegment];
        private int _tick;
        private Corridor _route;
        private float _s0, _z0, _ground;
        private Vector3 _forward;

        public PathSweep(Probe probe, Vehicle truck, float nose)
        {
            _probe = probe;
            _truck = truck;
            _nose = nose;
        }

        public Corridor Route { get; set; }

        internal Probe Probe => _probe;

        /// <summary>Dónde iba el camión en la ruta (negativo: no se sabe); la búsqueda se limita a su alrededor.</summary>
        public float Hint { get; set; } = -1f;

        /// <summary>Dónde está el camión en la ruta, medido en el último barrido.</summary>
        public float TruckAt => _s0;

        /// <summary>Metros por la carretera hasta lo primero fijo; 999 si no hay.</summary>
        public float FixedAt { get; private set; } = 999f;

        /// <summary>Distancia al objeto empujable más cercano delante, en los rayos bajos (999 si no hay).</summary>
        public float PushAt { get; private set; } = 999f;
        public Vector3 FixedPoint { get; private set; }

        /// <summary>El primer tramo con obstáculo cierra los tres rayos bajos.</summary>
        public bool Full { get; private set; }
        public float MovingAt { get; private set; } = 999f;
        public float MovingSpeed { get; private set; }
        public float CurveSpeed { get; private set; } = 99f;
        public float CurveDist { get; private set; } = 999f;

        /// <summary>Cuánto se aparta el camión del eje de la ruta; positivo, a la izquierda.</summary>
        public float Offset { get; private set; }

        public IEnumerable<(Vector3 From, Vector3 To, Color Color)> Lines()
        {
            foreach (var ray in _rays)
                if (ray.From != Vector3.Zero)
                    yield return (ray.From, ray.To, ray.Kind == 1 ? Color.Red : ray.Kind == 2 ? Color.Yellow : ray.Kind == 3 ? Color.Orange : Color.LimeGreen);
        }

        public void Scan()
        {
            _route = Route != null && Route.Length > 1f ? Route : null;
            _forward = _truck.ForwardVector;
            _forward.Z = 0f;
            _forward.Normalize();
            _ground = _truck.Position.Z - _probe.Floor;
            _s0 = 0f;
            Offset = 0f;
            if (_route != null)
            {
                _s0 = Hint < 0f ? _route.Along(_truck.Position, out _) : _route.Along(_truck.Position, Hint - 30f, Hint + 80f, out _);
                var p0 = _route.PointAt(_s0);
                _z0 = p0.Z;
                var tangent = _route.PointAt(_s0 + 3f) - p0;
                tangent.Z = 0f;
                if (tangent.LengthSquared() > 0.01f)
                {
                    tangent.Normalize();
                    var q = _truck.Position - p0;
                    Offset = Math.Max(-6f, Math.Min(6f, tangent.X * q.Y - tangent.Y * q.X));
                }
            }
            // Lo cercano en cada tick; lo lejano, la mitad en cada uno.
            for (int i = 0; i < Segments; i++)
                if (i < 4 || i % 2 == _tick % 2) Cast(i);
            _tick++;
            Summarize();
            Curves();
        }

        private Vector3 Point(float s, out Vector3 left)
        {
            if (_route == null)
            {
                left = new Vector3(-_forward.Y, _forward.X, 0f);
                return _truck.Position + _forward * s - new Vector3(0f, 0f, _truck.Position.Z - _ground);
            }
            var p = _route.PointAt(s);
            var t = _route.PointAt(s + 2f) - p;
            t.Z = 0f;
            if (t.LengthSquared() > 0.01f) t.Normalize();
            else t = _forward;
            left = new Vector3(-t.Y, t.X, 0f);
            p += left * Offset;
            p.Z = p.Z - _z0 + _ground;
            return p;
        }

        private void Cast(int segment)
        {
            float a = _s0 + _nose + 0.5f + segment * Step;
            var start = Point(a, out var left);
            var end = Point(a + Step, out _);
            for (int k = 0; k < PerSegment; k++)
            {
                float lateral = k < LowRays ? (k - LowRays / 2) * Spacing : ExtraOffsets[k - LowRays];
                var lift = new Vector3(0f, 0f, k < LowRays ? Low : k - LowRays < 5 ? Mid : High);
                var from = start + left * lateral + lift;
                var to = end + left * lateral + lift;
                var hit = _probe.Cast(from, to);
                // Sin presupuesto de rayos se conserva la lectura anterior.
                if (hit.Skipped) continue;
                var ray = new Ray { From = from, To = hit.Blocked ? hit.At : to, At = hit.At };
                if (hit.Blocked)
                {
                    ray.Kind = hit.Moving ? 2 : hit.Pushable ? 3 : 1;
                    ray.Along = _nose + 0.5f + segment * Step + from.DistanceTo2D(hit.At);
                    if (hit.Moving && hit.Entity != null) ray.Speed = hit.Entity.Velocity.Length();
                    ray.Entity = hit.Entity;
                }
                _rays[segment * PerSegment + k] = ray;
            }
        }

        /// <summary>Qué es lo fijo que tiene delante (a menos de 60 m), para los logs.</summary>
        public string FixedWhy { get; private set; }

        private Entity _watch;
        private string _watchText;
        private Vector3 _watchPos;

        // Lo que tomó por fijo y desaparece o se mueve al chocar no era fijo: se anota y el catálogo lo aprende.
        private void CheckWatched()
        {
            if (_watch == null) return;
            bool gone = !_watch.Exists();
            if (!gone && _watch.Position.DistanceTo(_watchPos) <= 1.5f)
            {
                if (_truck.Position.DistanceTo(_watchPos) > 45f) _watch = null;
                return;
            }
            if (_truck.Position.DistanceTo(_watchPos) < 25f)
            {
                Diagnostics.StuckLog.Add(_watchPos, $"obstáculo tomado por fijo {(gone ? "desapareció" : "se movió")}: {_watchText}");
                if (!gone) Memory.ObjectCatalog.Pushed(_watch.Model.Hash);
            }
            _watch = null;
        }

        private void Summarize()
        {
            CheckWatched();
            Entity fixedEntity = null;
            FixedAt = MovingAt = PushAt = 999f;
            Full = false;
            MovingSpeed = 0f;
            bool first = true;
            for (int i = 0; i < Segments; i++)
            {
                int fixedLow = 0;
                float nearest = 999f;
                Vector3 where = Vector3.Zero;
                for (int k = 0; k < PerSegment; k++)
                {
                    var ray = _rays[i * PerSegment + k];
                    if (ray.Kind == 2 && k < LowRays && ray.Along < MovingAt)
                    {
                        MovingAt = ray.Along;
                        MovingSpeed = ray.Speed;
                    }
                    if (ray.Kind == 3 && k < LowRays && ray.Along < PushAt) PushAt = ray.Along;
                    if (ray.Kind != 1) continue;
                    if (k < LowRays) fixedLow++;
                    if (ray.Along < nearest)
                    {
                        nearest = ray.Along;
                        where = ray.At;
                    }
                }
                if (nearest >= 999f) continue;
                if (nearest < FixedAt)
                {
                    FixedAt = nearest;
                    FixedPoint = where;
                    for (int k = 0; k < PerSegment; k++)
                    {
                        var ray = _rays[i * PerSegment + k];
                        if (ray.Kind == 1 && Math.Abs(ray.Along - nearest) < 0.01f) fixedEntity = ray.Entity;
                    }
                }
                if (first) Full = fixedLow >= LowRays - 2;
                first = false;
            }
            if (FixedAt < 30f && fixedEntity != null && (_watch == null || _watch.Handle != fixedEntity.Handle))
            {
                _watch = fixedEntity;
                _watchPos = fixedEntity.Position;
                _watchText = Classifier.Describe(fixedEntity);
            }
            FixedWhy = FixedAt >= 60f ? null : fixedEntity == null ? "mapa (sin entidad)"
                : _watch != null && _watch.Handle == fixedEntity.Handle ? _watchText : "aún lejos";
        }

        // Radio de las curvas por delante: cuanto más cerradas, más despacio.
        private void Curves()
        {
            CurveSpeed = 99f;
            CurveDist = 999f;
            if (_route == null) return;
            for (float d = 0f; d <= 80f; d += 10f)
            {
                var p0 = _route.PointAt(_s0 + d);
                var p1 = _route.PointAt(_s0 + d + 20f);
                var p2 = _route.PointAt(_s0 + d + 40f);
                float a = p1.DistanceTo2D(p2), b = p0.DistanceTo2D(p2), c = p0.DistanceTo2D(p1);
                float area2 = Math.Abs((p1.X - p0.X) * (p2.Y - p0.Y) - (p1.Y - p0.Y) * (p2.X - p0.X));
                float radius = area2 < 0.5f ? 1000f : a * b * c / (2f * area2);
                // Con remolque, más de ~4,5 m/s² laterales lo hace barrer la curva por fuera: una de 13 m de radio se toma a 7 m/s, no a 12.
                float v = Math.Max(5f, Math.Min(99f, (float)Math.Sqrt(4.5f * radius)));
                if (v >= CurveSpeed) continue;
                CurveSpeed = v;
                CurveDist = d;
            }
        }

        /// <summary>Puntos de la ruta por delante, a la altura del camión, para probar el remolque en curva.</summary>
        public List<Vector3> Ahead(float length)
        {
            var points = new List<Vector3>();
            for (float d = 0f; d <= length; d += 5f) points.Add(Point(_s0 + d, out _));
            return points;
        }
    }
}
