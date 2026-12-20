using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Los costados de la ruta: en varios puntos por delante, rayos perpendiculares a cada lado miden cuánto sitio hay hasta
    /// una valla, muro o poste fijo. Si el camión (y el remolque, que se abre en las curvas) no cabe con holgura, el punto al
    /// que se le manda se corre hacia el lado libre, para que no vaya pegado ni se enganche en paralelo.
    /// </summary>
    internal sealed class SideClear
    {
        // Más densos cerca, donde las curvas cambian la dirección del lado a cada pocos metros.
        // Un punto cada 0,75 m: un poste de 20 cm queda entre como mucho dos puntos.
        private static readonly float[] Ahead = Enumerable.Range(1, 80).Select(i => i * 0.75f).ToArray();
        // Cuatro alturas: de los bordillos y vallas bajas a los postes, cables y ramas a la altura del remolque.
        private static readonly float[] Heights = { 0.4f, 1.0f, 1.6f };
        private const int PerTick = 20;
        private const float Reach = 5.5f, Need = 2.4f, MaxShift = 2.5f, Lane = 2f, Smooth = 0.25f;

        private readonly Probe _probe;
        private readonly Vehicle _truck;
        private readonly float[] _left = Enumerable.Repeat(Reach, Ahead.Length).ToArray(), _right = Enumerable.Repeat(Reach, Ahead.Length).ToArray();
        // Las 4 líneas de cada punto (izquierda y derecha, dos alturas): se sustituyen al repasar ese punto.
        private readonly (Vector3 From, Vector3 To, Color Color)[][] _lines = new (Vector3, Vector3, Color)[Ahead.Length][];
        private int _slot, _lineAt;
        private readonly float[] _at = new float[Ahead.Length];
        private int _tick, _logAt;

        public SideClear(Probe probe, Vehicle truck)
        {
            _probe = probe;
            _truck = truck;
        }

        /// <summary>Cuánto se corre el punto al que va, hacia la derecha (negativo: a la izquierda).</summary>
        public float Shift { get; private set; }

        private readonly List<(float S, float Shift)> _profile = new List<(float, float)>();
        private const float Slope = 0.4f;

        /// <summary>
        /// Perfil lateral por delante, calculado con lo que han medido los rayos (hasta dónde llegó cada uno antes de chocar):
        /// en cada punto, el desplazamiento mínimo que deja la holgura a ambos lados. Las exigencias de más adelante se propagan
        /// hacia atrás con una pendiente suave, así el camión empieza a reorientarse antes de llegar al muro.
        /// </summary>
        private void BuildProfile()
        {
            var points = new List<(float S, float Lo, float Hi)>();
            for (int i = 0; i < Ahead.Length; i++)
            {
                if (_lines[i] == null) continue;
                float lo = Math.Max(-MaxShift, Need - _left[i]), hi = Math.Min(MaxShift, _right[i] - Need);
                if (lo > hi) lo = hi = (lo + hi) / 2f;
                points.Add((_at[i], lo, hi));
            }
            points.Sort((a, b) => a.S.CompareTo(b.S));
            _profile.Clear();
            if (points.Count == 0) return;
            var shift = points.Select(p => Math.Max(p.Lo, Math.Min(p.Hi, 0f))).ToArray();
            // Hacia atrás: lo que se necesita más adelante se empieza a hacer antes.
            for (int i = points.Count - 2; i >= 0; i--)
            {
                float step = Slope * Math.Max(0.5f, points[i + 1].S - points[i].S);
                float want = Math.Max(shift[i + 1] - step, Math.Min(shift[i + 1] + step, shift[i]));
                // Sin salirse de lo que cabe en su propio punto.
                shift[i] = Math.Max(points[i].Lo, Math.Min(points[i].Hi, want));
            }
            // Hacia delante: sin saltos bruscos entre puntos.
            for (int i = 1; i < points.Count; i++)
            {
                float step = Slope * Math.Max(0.5f, points[i].S - points[i - 1].S);
                shift[i] = Math.Max(points[i].Lo, Math.Min(points[i].Hi, Math.Max(shift[i - 1] - step, Math.Min(shift[i - 1] + step, shift[i]))));
            }
            for (int i = 0; i < points.Count; i++) _profile.Add((points[i].S, shift[i]));
        }

        /// <summary>El desplazamiento previsto en el punto s de la ruta (derecha positivo), del perfil de los rayos.</summary>
        public float ShiftAt(float s)
        {
            if (_profile.Count == 0) return 0f;
            if (s <= _profile[0].S) return _profile[0].Shift;
            for (int i = 1; i < _profile.Count; i++)
            {
                if (s > _profile[i].S) continue;
                float k = (s - _profile[i - 1].S) / Math.Max(0.01f, _profile[i].S - _profile[i - 1].S);
                return _profile[i - 1].Shift + (_profile[i].Shift - _profile[i - 1].Shift) * k;
            }
            return _profile[_profile.Count - 1].Shift;
        }

        public IEnumerable<(Vector3 From, Vector3 To, Color Color)> Lines() => _lines.Where(l => l != null).SelectMany(l => l);

        /// <param name="aimS">Dónde de la ruta está el punto al que se manda al camión: el desplazamiento se calcula con lo que hay a su alrededor.</param>
        public void Update(Corridor route, float sTruck, float end, float aimS, string tag)
        {
            if (route == null) { Shift = 0f; return; }
            // Cuatro puntos por tick (ocho rayos cada uno): el presupuesto de rayos es de todos los camiones.
            for (int k = 0; k < PerTick; k++)
            {
                int i = (_tick * PerTick + k) % Ahead.Length;
                Probe(route, sTruck, Math.Min(end, sTruck + Ahead[i]), i);
            }
            _tick++;
            // Solo cuentan los puntos medidos junto al destino (±12 m): en una curva, lo que hay en cada tramo manda en ese tramo.
            BuildProfile();
            float left = Reach, right = Reach;
            for (int i = 0; i < Ahead.Length; i++)
            {
                if (Math.Abs(_at[i] - aimS) > 12f) continue;
                left = Math.Min(left, _left[i]);
                right = Math.Min(right, _right[i]);
            }
            float want = ShiftAt(aimS);
            Shift += (want - Shift) * Smooth;
            if (Math.Abs(Shift) > 0.5f && Game.GameTime >= _logAt)
            {
                _logAt = Game.GameTime + 3000;
                Diagnostics.StuckLog.Add(_truck.Position, $"[{tag}] vallas a los lados: libre izq {left:0.0} m der {right:0.0} m → corre la ruta {Shift:0.0} m a la {(Shift > 0 ? "derecha" : "izquierda")}");
            }
        }

        private void Probe(Corridor route, float sTruck, float s, int i)
        {
            var centre = route.PointAt(s);
            var way = route.PointAt(s + 2f) - centre;
            way.Z = 0f;
            if (way.LengthSquared() < 0.01f) return;
            way.Normalize();
            var right = new Vector3(way.Y, -way.X, 0f);
            float ground = _truck.Position.Z - _probe.Floor;
            float z = centre.Z - route.PointAt(sTruck).Z + ground;
            // Se mide desde la línea por la que va el camión (a la derecha del eje), no desde el eje.
            var origin = centre + right * Lane;
            float l = Reach, r = Reach;
            _slot = i;
            _at[i] = s;
            _lines[i] = new (Vector3, Vector3, Color)[Heights.Length * 2];
            _lineAt = 0;
            foreach (float height in Heights)
            {
                var from = new Vector3(origin.X, origin.Y, z + height);
                l = Math.Min(l, Side(from, -right));
                r = Math.Min(r, Side(from, right));
            }
            _left[i] = l;
            _right[i] = r;
        }

        // Metros libres hasta lo primero fijo en esa dirección; lo que se mueve o se atropella no cuenta.
        private float Side(Vector3 from, Vector3 direction)
        {
            var to = from + direction * Reach;
            var hit = _probe.Cast(from, to);
            bool fixedHit = hit.Blocked && !hit.Moving && !hit.Pushable && !hit.Skipped;
            if (!hit.Skipped && _lineAt < Heights.Length * 2) _lines[_slot][_lineAt++] = (from, fixedHit ? hit.At : to, fixedHit ? Color.Red : Color.Cyan);
            return fixedHit ? from.DistanceTo2D(hit.At) : Reach;
        }
    }
}
