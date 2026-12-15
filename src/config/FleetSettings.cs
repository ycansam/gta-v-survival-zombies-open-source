namespace UltimoRefugio.Config
{
    internal enum Tier { Control, Base, Fortaleza, Aerodromo }

    /// <summary>Qué vehículos puede haber según la importancia del puesto.</summary>
    internal static class FleetSettings
    {
        public static string[] Models(Tier tier)
        {
            switch (tier)
            {
                case Tier.Control: return new[] { "crusader", "mesa3", "barracks", "squaddie" };
                case Tier.Base: return new[] { "barracks", "insurgent", "nightshark", "halftrack", "barracks3", "vetir", "crusader" };
                case Tier.Fortaleza: return new[] { "rhino", "apc", "khanjali", "barrage", "insurgent", "halftrack", "barracks3" };
                default: return new[] { "lazer", "hydra", "savage", "buzzard", "valkyrie", "cargobob", "rhino", "apc" };
            }
        }

        public static int Count(Tier tier) => tier == Tier.Control ? 2 : tier == Tier.Base ? 3 : tier == Tier.Fortaleza ? 4 : 5;

        // Los refuerzos se ponen más serios con cada tanda.
    }
}
