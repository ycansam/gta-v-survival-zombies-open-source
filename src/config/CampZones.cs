using System.Collections.Generic;
using System.Linq;
using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>Terreno de los campamentos: dentro no hay coches ni restos.</summary>
    internal static class CampZones
    {
        public const float Clear = 22f, Interior = 17f;

        /// <summary>Dónde se quiere cada campamento, sin contar las fortalezas.</summary>
        public static readonly List<Vector3> Homes = OutpostSettings.All.Where(o => o.Military)
            .Select(o => o.Position + new Vector3(OutpostSettings.RefugeesDistance, 0f, 0f))
            .Concat(OutpostSettings.All.Where(o => !o.Military).Select(o => o.Position)).ToList();

        // Donde acabó montándose cada uno, que puede estar unos metros más allá.
        private static readonly List<Vector3> Settled = new List<Vector3>();

        public static void Add(Vector3 site) => Settled.Add(site);

        public static bool Blocked(Vector3 point, float radius = Clear) =>
            Homes.Concat(Settled).Any(h => h.DistanceTo2D(point) < radius);
    }
}
