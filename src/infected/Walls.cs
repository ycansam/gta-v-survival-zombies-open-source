using GTA;
using GTA.Math;

namespace UltimoRefugio.Infected
{
    /// <summary>Comprueba si hay pared entre dos puntos: sin camino libre no se avanza en línea recta.</summary>
    internal static class Walls
    {
        private const float Chest = 0.9f;

        public static bool Between(Vector3 from, Vector3 to, Entity ignore)
        {
            var hit = World.Raycast(from + new Vector3(0f, 0f, Chest), to + new Vector3(0f, 0f, Chest),
                IntersectFlags.Map | IntersectFlags.Objects, ignore);
            return hit.DidHit;
        }
    }
}
