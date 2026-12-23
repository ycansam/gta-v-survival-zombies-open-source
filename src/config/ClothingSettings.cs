namespace UltimoRefugio.Config
{
    /// <summary>Ropero y frío.</summary>
    internal static class ClothingSettings
    {
        public const int ClosetLimit = 40;
        /// <summary>Cada cuánto se revisa la intemperie y partes cubiertas que piden lluvia y nieve.</summary>
        public const int ExposureMs = 30000, RainNeeds = 3, SnowNeeds = 4, SnowDamage = 3;
        /// <summary>Hambre extra (sobre 100) por cada revisión a la intemperie sin abrigo.</summary>
        public const float ExposureFood = 1.5f;
    }
}
