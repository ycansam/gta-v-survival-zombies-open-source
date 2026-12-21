using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>
    /// Búnkeres: refugios militares en lugares apartados. Coordenadas aproximadas: el mod apoya todo en el
    /// suelo medido en vivo. El nivel (1-3) sube el botín y el peligro de la zona.
    /// </summary>
    internal static class BunkerSites
    {
        internal sealed class Site
        {
            public Site(string name, float x, float y, float z, int level)
            {
                Name = name;
                Position = new Vector3(x, y, z);
                Level = level;
            }

            public string Name { get; }
            public Vector3 Position { get; }
            public int Level { get; }
        }

        public const float ShowRadius = 130f;

        public static readonly Site[] All =
        {
            new Site("Búnker del Chiliad", 501f, 5604f, 797f, 3),
            new Site("Búnker de la cantera de Davis", 2960f, 2780f, 40f, 2),
            new Site("Búnker de los laboratorios", 3600f, 3720f, 30f, 3),
            new Site("Búnker de la central eléctrica", 2750f, 1580f, 24f, 2),
            new Site("Búnker del aserradero", -540f, 5330f, 70f, 1),
        };
    }
}
