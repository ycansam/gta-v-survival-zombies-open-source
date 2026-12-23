using System.Linq;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Scenario
{
    /// <summary>Cuántos infectados corresponden a una posición.</summary>
    internal static class Zones
    {
        /// <summary>Código de la zona del juego; la altura no cuenta.</summary>
        public static string Name(Vector3 position) =>
            Function.Call<string>(Hash.GET_NAME_OF_ZONE, position.X, position.Y, 30f);

        /// <summary>La red de carreteras, que manda sobre el campo y la montaña.</summary>
        public static RoadCover Roads;

        /// <summary>El alivio tras muertes repetidas (lo pone la partida en curso).</summary>
        public static Infected.DeathRelief Relief;

        /// <summary>Cuántos quedan de <paramref name="count"/> infectados en ese punto con el alivio.</summary>
        public static int Eased(int count, Vector3 at, float share = 0.5f) => Relief?.Scale(count, at.X, at.Y, share) ?? count;

        public static Density At(Vector3 position)
        {
            string zone = Name(position);
            var density = DensitySettings.Of(zone);
            if (Roads == null || density != Density.Country && density != Density.Mountain) return density;
            switch (Roads.At(position))
            {
                case RoadKind.Highway: return Density.Highway;
                case RoadKind.Paved: return Density.Road;
                case RoadKind.Track: return density;
                default:
                    return DensitySettings.InEmptySpot(position) ? Density.Empty : density;
            }
        }

        public static int Quota(Vector3 position) =>
            Night.Is ? DayQuota(position) * 169 / 100 : DayQuota(position); // x1,35 de noche, +25 % encima

        private static int DayQuota(Vector3 position)
        {
            int quota = DensitySettings.Quota(At(position));
            if (quota > 0 && WorldSettings.Hotspots.Any(h => h.DistanceTo2D(position) < WorldSettings.HotspotRadius))
                quota += WorldSettings.HotspotBonus;
            return (int)System.Math.Round(quota * DensitySettings.Multiplier * DensitySettings.ZombieCountScale);
        }
    }
}
