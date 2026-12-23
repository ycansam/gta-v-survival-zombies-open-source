using System.Linq;
using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>Zonas protegidas con recursos: ningún infectado nace dentro y su gente planta cara.</summary>
    internal static class SafeZones
    {
        private const float RefugeesZone = 42f;

        /// <summary>El refugio propio, si se ha fijado uno.</summary>
        public static Vector3? Home { get; set; }

        /// <summary>Donde está el jugador mientras dura una cinemática.</summary>
        public static Vector3? Scene { get; set; }

        public static bool Contains(Vector3 point, float margin = 0f) =>
            Scene is Vector3 scene && scene.DistanceTo2D(point) < 45f + margin
            || Home is Vector3 home && home.DistanceTo2D(point) < SurvivalSettings.RefugeRadius + margin
            || CampaignZones.All.Any(z => z.Center.DistanceTo2D(point) < z.Radius + margin)
            || StrongholdSettings.All.Any(s => !s.Army && s.Center.DistanceTo2D(point) < StrongholdSettings.Radius * 1.3f + margin)
            || OutpostSettings.All.Any(o => o.Position.DistanceTo2D(point) < Radius(o) + margin
                // Las bases tienen al lado su campamento de refugiados.
                || o.Military && !o.Checkpoint
                    && (o.Position + new Vector3(OutpostSettings.RefugeesDistance, 0f, 0f)).DistanceTo2D(point)
                        < RefugeesZone + margin);

        /// <summary>El centro del refugio en el que está ese punto, si está en alguno.</summary>
        public static Vector3? CenterOf(Vector3 point)
        {
            var centers = StrongholdSettings.All.Where(s => !s.Army).Select(s => s.Center)
                .Concat(OutpostSettings.All.Select(o => o.Position))
                .Concat(CampaignZones.All.Select(z => z.Center));
            if (Home is Vector3 home) centers = centers.Concat(new[] { home });
            return Contains(point)
                ? centers.OrderBy(c => c.DistanceTo2D(point)).Cast<Vector3?>().FirstOrDefault() : null;
        }

        // Algo más ancho que su muro.
        public static float Radius(Outpost o) =>
            !o.Military ? 52f : o.Tier == Tier.Aerodromo ? 65f : o.Tier == Tier.Fortaleza ? 45f : 35f;
    }
}
