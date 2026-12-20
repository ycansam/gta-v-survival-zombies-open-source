using System.Collections.Generic;
using GTA.Math;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Alisa la ruta del GPS: los nodos de carretera zigzaguean unos metros en los cruces y eso se leía como curvas
    /// cerradísimas. Quita los picos y redondea las esquinas.
    /// </summary>
    internal static class RouteSmooth
    {
        private const float Spur = 45f, Spacing = 8f;

        public static List<Vector3> Apply(List<Vector3> points)
        {
            if (points.Count < 3) return points;
            var line = Despike(points);
            for (int pass = 0; pass < 1; pass++) line = Round(line);
            return Resample(line);
        }

        // Un punto que obliga a volver sobre sus pasos en menos de unos metros es ruido, no carretera.
        private static List<Vector3> Despike(List<Vector3> points)
        {
            var result = new List<Vector3>(points);
            for (int i = result.Count - 2; i >= 1; i--)
            {
                var a = result[i] - result[i - 1];
                var b = result[i + 1] - result[i];
                a.Z = 0f;
                b.Z = 0f;
                if (a.Length() > Spur || b.Length() > Spur || a.Length() < 0.1f || b.Length() < 0.1f) continue;
                if (Vector3.Dot(Vector3.Normalize(a), Vector3.Normalize(b)) < -0.2f) result.RemoveAt(i);
            }
            return result;
        }

        // Chaikin: cada tramo cede un cuarto de cada extremo; los extremos de la ruta no se mueven.
        private static List<Vector3> Round(List<Vector3> line)
        {
            var result = new List<Vector3> { line[0] };
            for (int i = 0; i < line.Count - 1; i++)
            {
                result.Add(line[i] * 0.75f + line[i + 1] * 0.25f);
                result.Add(line[i] * 0.25f + line[i + 1] * 0.75f);
            }
            result.Add(line[line.Count - 1]);
            return result;
        }

        private static List<Vector3> Resample(List<Vector3> line)
        {
            var result = new List<Vector3> { line[0] };
            foreach (var p in line)
                if (p.DistanceTo2D(result[result.Count - 1]) >= Spacing) result.Add(p);
            var last = line[line.Count - 1];
            if (result[result.Count - 1] != last) result.Add(last);
            return result;
        }
    }
}
