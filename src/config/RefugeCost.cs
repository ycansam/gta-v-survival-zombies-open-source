namespace UltimoRefugio.Config
{
    /// <summary>Materiales (ids de ItemCatalog) que cuesta quedarse con un refugio. Se ajusta aquí.</summary>
    internal static class RefugeCost
    {
        public static readonly (string Id, int Count)[] Materials =
        {
            ("scrap", 10),
            ("planks", 6),
            ("car_parts", 2),
        };

        /// <summary>Distancia máxima al coche personal para contar y gastar lo que lleva dentro.</summary>
        public const float CarReach = 60f;
    }
}
