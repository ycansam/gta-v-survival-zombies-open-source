using System;
using System.Collections.Generic;
using GTA.Math;

namespace UltimoRefugio.Convoys
{
    /// <summary>Comprueba si un camión con remolque puede recorrer un camino sin que el remolque choque ni se cruce.</summary>
    internal static class TrailerModel
    {
        private const float Step = 0.5f, MaxArticulation = 45f, MinRadius = 8f, Half = 1.2f, Slack = 0.3f;

        /// <param name="trailerLength">Largo del remolque; 0 si no lleva.</param>
        /// <param name="occupied">Hay algo a menos de r metros del punto.</param>
        /// <returns>Falso con el motivo si el remolque no lo hace.</returns>
        public static bool Feasible(IReadOnlyList<Vector3> path, float trailerLength, Func<Vector3, float, bool> occupied, float startArticulation, out string why)
        {
            why = null;
            if (path.Count < 2) return true;
            float l2 = Math.Max(1f, trailerLength - 1.5f);
            var corridor = new UltimoRefugio.Scenario.Corridor("tmp", path);
            var hitch = path[0];
            var first = path[1] - path[0];
            first.Z = 0f;
            first.Normalize();
            var lead = startArticulation * (float)Math.PI / 180f;
            var trailerWay = new Vector3(first.X * (float)Math.Cos(lead) - first.Y * (float)Math.Sin(lead), first.X * (float)Math.Sin(lead) + first.Y * (float)Math.Cos(lead), 0f);
            var axle = hitch - trailerWay * l2;
            float heading = (float)Math.Atan2(first.Y, first.X);
            for (float s = Step; s <= corridor.Length; s += Step)
            {
                var now = corridor.PointAt(s);
                var move = now - hitch;
                float turned = Wrap((float)Math.Atan2(move.Y, move.X) - heading);
                // Más cerrado que el radio mínimo del camión.
                if (move.Length() > 0.1f && Math.Abs(turned) / Step > 1f / MinRadius)
                {
                    why = "curva demasiado cerrada";
                    return false;
                }
                heading += turned;
                hitch = now;
                // Curva de persecución: el eje del remolque sigue al enganche a distancia fija.
                var pull = hitch - axle;
                pull.Z = 0f;
                pull.Normalize();
                axle = hitch - pull * l2;
                float angle = Math.Abs(Wrap((float)Math.Atan2(pull.Y, pull.X) - heading)) * 180f / (float)Math.PI;
                if (angle > MaxArticulation)
                {
                    why = $"remolque a {angle:0}°";
                    return false;
                }
                for (float along = 0f; along <= l2; along += 1.5f)
                    if (trailerLength > 0f && occupied(axle + pull * along, Half + Slack))
                    {
                        why = "el remolque choca";
                        return false;
                    }
            }
            return true;
        }

        private static float Wrap(float a)
        {
            while (a > Math.PI) a -= 2f * (float)Math.PI;
            while (a < -Math.PI) a += 2f * (float)Math.PI;
            return a;
        }
    }
}
