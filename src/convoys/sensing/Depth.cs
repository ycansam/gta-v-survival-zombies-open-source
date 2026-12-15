using GTA;
using GTA.Math;

namespace UltimoRefugio.Convoys
{
    /// <summary>Mira por encima de lo que tapa el camino para saber cuánto fondo tiene: una valla es fina; una casa, no.</summary>
    internal static class Depth
    {
        private static readonly float[] Steps = { 2f, 5f, 9f, 14f };
        private const IntersectFlags Solid = (IntersectFlags)(1 | 2 | 16);

        /// <returns>Metros hasta ver suelo detrás del obstáculo; 99 si no lo hay en 14 m.</returns>
        public static float Behind(Vehicle truck, Vector3 hit, Vector3 forward)
        {
            forward.Z = 0f;
            forward.Normalize();
            foreach (float step in Steps)
            {
                var top = hit + forward * step + new Vector3(0f, 0f, 5f);
                var result = World.Raycast(top, top - new Vector3(0f, 0f, 8f), Solid, truck);
                if (!result.DidHit || System.Math.Abs(result.HitPosition.Z - truck.Position.Z) < 1.2f) return step;
            }
            return 99f;
        }
    }
}
