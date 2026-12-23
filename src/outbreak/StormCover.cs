namespace UltimoRefugio.Scenario
{
    /// <summary>Lo que el mal tiempo tapa al jugador: la lluvia apaga sus ruidos y estorba la vista de los infectados.</summary>
    internal static class StormCover
    {
        /// <summary>Multiplicador de la distancia a la que te ven (1 = sin tapar).</summary>
        public static float Sight { get; private set; } = 1f;

        /// <summary>Multiplicador de la distancia a la que te oyen (1 = sin tapar).</summary>
        public static float Hearing { get; private set; } = 1f;

        /// <param name="weather">Nombre del tiempo del juego.</param>
        public static void Set(string weather)
        {
            switch (weather)
            {
                case "RAIN": Sight = 0.75f; Hearing = 0.65f; break;
                case "THUNDER": Sight = 0.6f; Hearing = 0.5f; break;
                default: Sight = 1f; Hearing = 1f; break;
            }
        }
    }
}
