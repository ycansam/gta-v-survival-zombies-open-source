using GTA;
using GTA.Math;

namespace UltimoRefugio.Infected
{
    /// <summary>Un punto en alto (tejado, plataforma) no tiene camino: se cambia por el suelo accesible que tiene debajo.</summary>
    internal static class Reachable
    {
        private const float High = 1.9f, Near = 25f;

        /// <param name="from">Dónde está quien tiene que llegar; su altura es la del suelo que se busca.</param>
        public static Vector3 Below(Vector3 at, Vector3 from)
        {
            if (at.Z - from.Z <= High) return at;
            var probe = new Vector3(at.X, at.Y, from.Z);
            var safe = World.GetSafeCoordForPed(probe, false);
            // En una cuesta el punto accesible está a la altura del ruido: se deja tal cual.
            if (safe != Vector3.Zero && safe.DistanceTo2D(at) < Near) return safe.Z < at.Z - High ? safe : at;
            float ground = World.GetGroundHeight(probe + new Vector3(0f, 0f, 1.5f));
            return ground != 0f ? new Vector3(at.X, at.Y, ground) : probe;
        }
    }
}
