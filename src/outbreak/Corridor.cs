using System;
using System.Collections.Generic;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Scenario
{
    /// <summary>Carril que se deja libre a través de un corte para que pasen los camiones.</summary>
    internal sealed class Corridor
    {
        public const float Half = 4f;
        private readonly float[] _starts;

        public Corridor(string id, IReadOnlyList<Vector3> line)
        {
            Id = id;
            Line = line;
            _starts = new float[line.Count];
            for (int i = 1; i < line.Count; i++) _starts[i] = _starts[i - 1] + line[i - 1].DistanceTo2D(line[i]);
        }

        public string Id { get; }
        public IReadOnlyList<Vector3> Line { get; }
        public float Length => _starts[_starts.Length - 1];

        /// <summary>Metros recorridos hasta la proyección del punto; fuera de los extremos se prolonga.</summary>
        public float Along(Vector3 point, out float lateral)
        {
            float best = float.MaxValue, along = 0f;
            for (int i = 0; i + 1 < Line.Count; i++)
            {
                var way = Line[i + 1] - Line[i];
                float length = _starts[i + 1] - _starts[i];
                if (length < 0.1f) continue;
                float t = ((point.X - Line[i].X) * way.X + (point.Y - Line[i].Y) * way.Y) / (length * length);
                float inside = Math.Max(0f, Math.Min(1f, t));
                float dx = point.X - (Line[i].X + way.X * inside), dy = point.Y - (Line[i].Y + way.Y * inside);
                float distance = (float)Math.Sqrt(dx * dx + dy * dy);
                if (distance >= best) continue;
                best = distance;
                bool beyond = i == 0 && t < 0f || i == Line.Count - 2 && t > 1f;
                along = _starts[i] + (beyond ? t : inside) * length;
            }
            lateral = best;
            return along;
        }

        /// <summary>Como <see cref="Along(Vector3, out float)"/>, pero solo entre dos puntos de la ruta (si no hay nada ahí, en toda).</summary>
        public float Along(Vector3 point, float from, float to, out float lateral)
        {
            float best = float.MaxValue, along = 0f;
            bool found = false;
            for (int i = 0; i + 1 < Line.Count; i++)
            {
                if (_starts[i + 1] < from || _starts[i] > to) continue;
                var way = Line[i + 1] - Line[i];
                float length = _starts[i + 1] - _starts[i];
                if (length < 0.1f) continue;
                float t = ((point.X - Line[i].X) * way.X + (point.Y - Line[i].Y) * way.Y) / (length * length);
                float inside = Math.Max(0f, Math.Min(1f, t));
                float dx = point.X - (Line[i].X + way.X * inside), dy = point.Y - (Line[i].Y + way.Y * inside);
                float distance = (float)Math.Sqrt(dx * dx + dy * dy);
                if (distance >= best) continue;
                best = distance;
                found = true;
                along = _starts[i] + inside * length;
            }
            if (!found) return Along(point, out lateral);
            lateral = best;
            return along;
        }

        public Vector3 PointAt(float s)
        {
            int i = 0;
            while (i + 2 < Line.Count && _starts[i + 1] < s) i++;
            var way = Line[i + 1] - Line[i];
            float length = Math.Max(0.1f, _starts[i + 1] - _starts[i]);
            return Line[i] + way * ((s - _starts[i]) / length);
        }

        /// <summary>Alguna parte de la pieza se mete en el carril.</summary>
        public bool Hits(int model, Vector3 at, Vector3 rotation)
        {
            float along = Along(at, out float lateral);
            // Descarte rápido: nada mide más de 30 m.
            if (lateral > Half + 15f || along < -15f || along > Length + 15f) return false;
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, model, min, max);
            Vector3 low = min.GetResult<Vector3>(), high = max.GetResult<Vector3>();
            // Volcado: se toma como un círculo.
            if (Math.Abs(rotation.X) > 30f || Math.Abs(rotation.Y) > 30f)
            {
                float radius = Math.Max(high.X - low.X, high.Y - low.Y) / 2f;
                return lateral < Half + radius && along > -radius && along < Length + radius;
            }
            double yaw = rotation.Z * Math.PI / 180.0;
            var right = new Vector3((float)Math.Cos(yaw), (float)Math.Sin(yaw), 0f);
            var forward = new Vector3(-right.Y, right.X, 0f);
            for (float x = low.X; ; x = Math.Min(high.X, x + 1f))
            {
                for (float y = low.Y; ; y = Math.Min(high.Y, y + 1f))
                {
                    float s = Along(at + right * x + forward * y, out float side);
                    if (side < Half && s >= 0f && s <= Length) return true;
                    if (y >= high.Y) break;
                }
                if (x >= high.X) break;
            }
            return false;
        }
    }
}
