using System;
using GTA.Math;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// El punto al que se manda al camión: cerca, sobre nuestra ruta y un poco a la derecha del eje, para que la
    /// conducción del juego no elija otro camino y siga la línea tanto por carretera como por campo.
    /// </summary>
    internal static class RouteFollower
    {
        private const float MinLook = 14f, MaxLook = 30f, LaneOffset = 2f;

        /// <summary>Hasta dónde por la ruta mira el punto de destino.</summary>
        public static float AimAt(float sTruck, float end, float speed) =>
            Math.Min(end, sTruck + Math.Max(MinLook, Math.Min(MaxLook, 8f + 1.6f * speed)));

        public static Vector3 Aim(Corridor route, float sTruck, float end, float speed, float extraRight = 0f)
        {
            float look = Math.Max(MinLook, Math.Min(MaxLook, 8f + 1.6f * speed));
            float s = Math.Min(end, sTruck + look);
            var way = route.PointAt(s + 2f) - route.PointAt(s);
            way.Z = 0f;
            var point = route.PointAt(s);
            if (way.LengthSquared() < 0.01f) return point;
            way.Normalize();
            return point + new Vector3(way.Y, -way.X, 0f) * (LaneOffset + extraRight);
        }
    }
}
