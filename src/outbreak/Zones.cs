using System.Linq;
using GTA.Math;
using UltimoRefugio.Config;

namespace UltimoRefugio.Scenario
{
    /// <summary>Cuántos infectados corresponden a una posición.</summary>
    internal static class Zones
    {
        public static int Quota(Vector3 position) =>
            Night.Is ? DayQuota(position) * 135 / 100 : DayQuota(position);

        private static int DayQuota(Vector3 position)
        {
            int quota = WorldSettings.WildInfected;
            if (position.Y < WorldSettings.CityMaxY) quota = WorldSettings.CityInfected;
            else if (WorldSettings.Towns.Any(t => t.DistanceTo2D(position) < WorldSettings.TownRadius))
                quota = WorldSettings.TownInfected;

            if (WorldSettings.Hotspots.Any(h => h.DistanceTo2D(position) < WorldSettings.HotspotRadius))
                quota += WorldSettings.HotspotBonus;
            return quota;
        }
    }
}
