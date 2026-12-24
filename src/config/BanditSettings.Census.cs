namespace UltimoRefugio.Config
{
    /// <summary>Población de bandidos de todo el mapa: cuántos son, cómo se reparten y cuándo toman cuerpo. Sin tipos del juego.</summary>
    internal static partial class BanditSettings
    {
        /// <summary>Bandidos vivos en total en todo el mapa.</summary>
        public const int Population = 30;
        /// <summary>Frecuencia de aparición de grupos (-25 %): la reposición se divide por esto. Cambiar aquí.</summary>
        public const float Frequency = 0.75f;
        /// <summary>Cada cuánto llega un grupo nuevo cuando faltan bandidos (4 min antes del -25 %).</summary>
        public const int RefillMs = (int)(240000 / Frequency);
        public const float GroupSeparation = 500f;
        /// <summary>Distancia mínima al jugador al repartir el censo y al reponerlo.</summary>
        public const float InitialMinDistance = 300f, RefillMinDistance = 800f;
        /// <summary>Toma cuerpo a esta distancia y lo pierde bien más allá.</summary>
        public const float MaterializeRadius = 250f, DematerializeRadius = 360f;
        /// <summary>Más allá de esto puede aparecer aunque se mire hacia allí; más cerca, solo fuera de la vista.</summary>
        public const float SeenFromRadius = 200f, NeverCloserThan = 100f;
        /// <summary>Con tantos grupos ya con cuerpo, otro solo aparece si el jugador se mete en su zona.</summary>
        public const int NearGroups = 2;
        public const float CrowdedRadius = 150f;
        /// <summary>Probabilidad (%) de que un grupo a pie espere emboscado en vez de patrullar.</summary>
        public const int AmbushChance = 30;

        // Rarezas de grupo, de común (0) a especial (4).
        public static readonly string[] RarityNames = { "común", "poco común", "raro", "élite", "especial" };
        public static readonly int[] RarityWeight = { 50, 28, 14, 6, 2 };
        public static readonly int[] SizeMin = { 2, 3, 4, 5, 6 };
        public static readonly int[] SizeMax = { 3, 4, 5, 7, 8 };
        public const int GroupMin = 2, GroupMax = 8;
        /// <summary>Probabilidad (%) de ir en vehículo y tope de vehículos por rareza.</summary>
        public static readonly int[] VehicleChance = { 39, 58, 78, 95, 100 };
        public static readonly int[] VehicleMax = { 1, 1, 2, 2, 3 };
        /// <summary>Probabilidad (%) de que un grupo motorizado persiga al jugador en vez de patrullar.</summary>
        public static readonly int[] ChaseChance = { 52, 65, 78, 91, 95 };
    }
}
