namespace UltimoRefugio.Config
{
    /// <summary>Materiales (ids de ItemCatalog) que cuesta contratar a cada tipo de persona y ajustes de contratar y despedir.</summary>
    internal static class HireCost
    {
        // Guardia, médico, mecánico y cocinero: reservados para cuando se contraten por rol; hoy solo se contrata al compañero genérico
        // (su habilidad se sortea al unirse).
        public static readonly (string Id, int Count)[] Guard = { ("scrap", 12), ("planks", 4) };
        public static readonly (string Id, int Count)[] Medic = { ("bandage", 6), ("scrap", 8), ("painkillers", 2) };
        public static readonly (string Id, int Count)[] Companion = { ("scrap", 10), ("food_can", 3) };
        // Sin uso hasta que el mecánico y el cocinero del refugio se contraten en vez de ser fijos.
        public static readonly (string Id, int Count)[] Mechanic = { ("scrap", 14), ("car_parts", 4) };
        public static readonly (string Id, int Count)[] Cook = { ("food_can", 8), ("scrap", 6) };

        /// <summary>Tiempo de juego (ms) sin poder contratar a nadie tras despedir a alguien.</summary>
        public const int RehireCooldownMs = 10 * 60 * 1000;

        /// <summary>Porcentaje del coste que se devuelve al despedir (0 = sin reembolso).</summary>
        public const int RefundPercent = 0;

        /// <summary>Distancia máxima para hablar con un compañero ya contratado.</summary>
        public const float Reach = 2.5f;
    }
}
