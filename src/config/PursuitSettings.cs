namespace UltimoRefugio.Config
{
    /// <summary>Cómo se rinden, cómo vuelven a su sitio y cómo se les despista.</summary>
    internal static class PursuitSettings
    {
        // Rastreo al perderte de vista.
        public const float SearchSight = 0.7f;
        public const int SearchMs = 15000, SearchLookMs = 6000;
        public const int AboveMemoryMs = 8000;

        // Presa en alto: cuándo se da por inalcanzable.
        public const int UnreachableMs = 20000, TryRouteMs = 3000, ClimbGraceMs = 2500, ClimbStaleMs = 10000;
        public const float Rise = 1.2f, Level = 0.8f, ClimbGain = 0.75f, SteepStart = 0.6f, SteepKeep = 0.3f, ClimbFlat = 40f, Still = 0.3f;

        // Lo que dura el desinterés.
        public const int RefuseMs = 120000, ReachedMs = 5000;
        public const float RefuseRadius = 60f, RefuseDrop = 1.2f, ReachedFlat = 15f, BoredRadius = 25f;

        // Cansancio en carrera. TireAfterMs = 0 lo desactiva.
        public static readonly int TireAfterMs = 25000;
        public const int TireSpreadMs = 5000, TiredMs = 10000;
        public const float TireNear = 6f, TiredSpeed = 1.5f;

        // Vuelta a su sitio, corriendo.
        public const float ReturnSpeed = 3f, ReturnMax = 250f, ReturnArrive = 3f;
        public const int ReturnRetryMs = 4000, ReturnMarginMs = 15000, ReturnMsPerMeter = 700;

        // Explosiones como señuelo.
        public const float LureRadius = NoiseSettings.Explosion, LureRingMin = 6f, LureRingMax = 10f, DullReach = 10f, BlastWatch = 250f, BlastSame = 6f;
        // Alrededor de la explosión deambulan sin pararse: corro de 6 a 20 m y cambio de sitio cada pocos segundos.
        public const float RoamMin = 6f, RoamMax = 20f, RoamSpeed = 1.6f;
        public const int RoamMs = 3500;
        public const int LureMs = 25000, DullMs = 3000, BlastPollMs = 50, BlastRepeatMs = 3000, BlastStaleMs = 1000;
    }
}
