using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>Cupo de infectados por zona y puntos calientes. Coordenadas aproximadas.</summary>
    internal static class WorldSettings
    {
        public const int CityInfected = 130;
        public const int TownInfected = 75;
        public const int WildInfected = 28;
        public const int HotspotBonus = 40;
        public const float HotspotRadius = 120f;
        public const float SceneLoadRadius = 280f;
        public const float TownRadius = 500f;

        // Los Santos queda al sur de esta coordenada Y.
        public const float CityMaxY = 300f;

        public static readonly Vector3[] Towns =
        {
            new Vector3(1700f, 3750f, 34f),   // Sandy Shores
            new Vector3(-100f, 6400f, 31f),   // Paleto Bay
            new Vector3(1690f, 4800f, 42f),   // Grapeseed
        };

        // Cortes sin guarnición en accesos y avenidas.
        public static readonly Vector3[] Roadblocks =
        {
            new Vector3(-1420f, -760f, 23f), new Vector3(-650f, -640f, 32f), new Vector3(400f, -620f, 29f),
            new Vector3(800f, -1000f, 26f), new Vector3(-330f, -1450f, 31f), new Vector3(1150f, -350f, 68f),
            new Vector3(-550f, 260f, 83f), new Vector3(550f, 250f, 103f), new Vector3(20f, -1500f, 29f),
        };

        public static readonly Vector3[] Hotspots =
        {
            new Vector3(215f, -920f, 30f),    // Legion Square
            new Vector3(300f, -585f, 43f),    // Hospital Pillbox
            new Vector3(430f, -980f, 30f),    // Comisaría de Mission Row
            new Vector3(-1200f, -1500f, 4f),  // Playa de Vespucci
            new Vector3(290f, 180f, 104f),    // Vinewood
            new Vector3(100f, -1940f, 21f),   // Davis
            new Vector3(-1040f, -2740f, 14f), // Aeropuerto
            new Vector3(1850f, 3690f, 34f),   // Sandy Shores
        };
    }
}
