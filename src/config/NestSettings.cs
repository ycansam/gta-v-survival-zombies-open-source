namespace UltimoRefugio.Config
{
    /// <summary>Un tamaño de nido: cuántos huevos tiene, qué calidad tiene su botín y cuántos objetos da.</summary>
    internal struct NestTier
    {
        public string Name;
        public int Eggs, Rolls;
        public float Quality;
    }

    /// <summary>Ajustes del nido nuevo (interruptor «nidos_nuevos»).</summary>
    internal static class NestSettings
    {
        /// <summary>Elementos secundarios que hay que destruir antes de poder quemar el nido principal.</summary>
        public const int EggsRequired = 3;
        /// <summary>Bidones de gasolina que consume una quema.</summary>
        public const int FuelCost = 1;
        public const int EggHealth = 2, BulletDamage = 2, BlowDamage = 1, BlowCooldownMs = 450;
        public const float EggHitRadius = 0.9f, BlowReach = 2.2f, ExplosionReach = 3f, FireReach = 1.3f;
        /// <summary>Duración del fuego, cadencia de las llamas y su distancia al centro.</summary>
        public const int BurnMs = 7000, FireEveryMs = 600;
        public const float FireMin = 0.5f, FireMax = 3.5f;
        /// <summary>Distancia del aviso de mantener (quemar), del texto de estado y de la etiqueta flotante.</summary>
        public const float BurnReach = 4.5f, StateRange = 8f, LabelRange = 140f, BlipRadius = 20f;
        /// <summary>Alcance del ruido de romper un huevo y del fuego del nido.</summary>
        public const float EggNoise = 55f, BurnNoise = 170f;
        /// <summary>Cría inicial repartida: uno cada tanto, no todos de golpe.</summary>
        public const int BirthStepMs = 350;

        private static readonly NestTier[] Tiers =
        {
            new NestTier { Name = "pequeño", Eggs = 4, Rolls = 2, Quality = 0.2f },
            new NestTier { Name = "mediano", Eggs = 5, Rolls = 3, Quality = 0.5f },
            new NestTier { Name = "grande", Eggs = 6, Rolls = 5, Quality = 0.85f },
        };

        public static NestTier Tier(int site) => Tiers[(site * 5 + site / 3) % Tiers.Length];
    }
}
