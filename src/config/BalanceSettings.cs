namespace UltimoRefugio.Config
{
    /// <summary>Límites de objetos valiosos, regeneración exterior y zonas infestadas.</summary>
    internal static class BalanceSettings
    {
        /// <summary>Lo que tarda una celda del mundo en poder volver a tener algo.</summary>
        public const int CellRegenSeconds = 2700;
        /// <summary>Épicos o mejores por zona en cada periodo, fuera de contenedores.</summary>
        public const int RarePerZone = 3, RarePeriodSeconds = 3600;
        public const int RarePerContainer = 1, RarePerInterior = 2;
        public const int InfestedCount = 8;
        public const float InfestedRadius = 60f, InfestedQuality = 0.25f;
        /// <summary>Peso de bebida y gasolina sobre lo que dice cada tabla (se suman a `grupo_drink` y `grupo_fuel` de botin.ini).</summary>
        public const float DrinkBoost = 2.5f, FuelBoost = 1.5f;
    }
}
