namespace UltimoRefugio.Config
{
    /// <summary>Ajustes de los bandidos: cuántos hay, cómo piensan y cuándo huyen de los infectados. Interruptor: bandidos_listos.</summary>
    internal static class BanditSettings
    {
        public const string Switch = "bandidos_listos";

        // Cantidad (antes: 3 grupos, emboscada 3-5, coche 2-3, cada 70-140 s).
        public const int MaxActive = 5;
        public const int MinMs = 45000, MaxMs = 100000;
        public const int AmbushMin = 5, AmbushMax = 9;
        public const int RaidMin = 3, RaidMax = 4;     // el coche tiene 4 plazas
        public const int DangerBonusHigh = 2, DangerBonusMid = 1;
        public const int QuotaHigh = (int)(130 * DensitySettings.ZombieReduction), QuotaMid = (int)(70 * DensitySettings.ZombieReduction); // umbrales previos escalados con la reducción
        /// <summary>Un bandido nuevo cada tanto, para no crear el grupo en un solo fotograma.</summary>
        public const int SpawnStepMs = 400;

        // Puntería moderada, sin aimbot.
        public const int AccuracyMin = 14, AccuracyMax = 28, ShootRate = 70;

        // Táctica.
        public const float AlertRadius = 40f;
        public const int FlankEveryMs = 7000, FlankReturnMs = 4500;
        public const float FlankMin = 18f, FlankMax = 70f, FlankSide = 20f;
        public const float WoundedFraction = 0.35f;
        public const int CoverMs = 6000, WoundedCooldownMs = 10000;
        public const int ThinkMs = 1200;

        // Huida ante los infectados.
        public const int CheckMs = 700;
        public const float PressureRadius = 25f, NearRadius = 20f, HurtNear = 8f;
        public const int PanicCount = 6;
        /// <summary>Hay inferioridad si los infectados cercanos superan a los bandidos vivos por este factor.</summary>
        public const float OutnumberFactor = 1.5f;
        public const int FewLeft = 1;             // con tantos o menos vivos (y grupo de 3+) huyen
        public const float FleeMin = 80f, FleeMax = 200f;
        public const int FleeTries = 10;
        public const float ArriveRadius = 15f, VehicleBoard = 35f;
        public const int FleeMaxMs = 45000, StuckCheckMs = 8000, MaxRetries = 2, CooldownMs = 20000;
    }
}
