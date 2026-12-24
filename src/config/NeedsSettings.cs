namespace UltimoRefugio.Config
{
    internal static class NeedsSettings
    {
        /// <summary>Los depósitos no se gastan; en falso vuelven las garrafas y gasolineras.</summary>
        public static readonly bool InfiniteFuel = false;

        // Minutos que tarda cada barra en vaciarse estando solo.
        public const float FoodMinutes = 18f;
        public const float WaterMinutes = 12f;
        public const float ExtraPerCompanion = 0.25f;
        public const float ConsumeBelow = 35f;
        public const float FoodPortion = 45f;
        public const float WaterPortion = 50f;
        public const int DamageIntervalMs = 6000;
        public const int Damage = 8;

        // Muertes por hambre o sed que recargan con las barras guardadas; la siguiente dentro de ese tiempo las llena.
        public const int StarvationDeaths = 3;
        public const int StarvationWindowMinutes = 30;

        public const float FullTankSeconds = 600f;
        public const float CanAmount = 40f;
        /// <summary>El bidón solo se ofrece por debajo de este nivel: antes estorbaba al abrir maleteros y puertas.</summary>
        public const float CanBelow = 10f;
        public const float StationAmount = 60f;
        public const float StationRadius = 14f;
        public const float RefuelReach = 3.5f;
        public const int RefuelHoldMs = 3000;
    }
}
