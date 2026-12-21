using GTA.Math;

namespace UltimoRefugio.Refuges
{
    /// <summary>Un sitio donde se puede registrar un refugio. La altura es orientativa: el suelo real se toma al activar el marcador.</summary>
    internal struct RefugePointSite
    {
        public readonly string Name;
        public readonly Vector3 Position;
        public RefugePointSite(string name, float x, float y, float z) { Name = name; Position = new Vector3(x, y, z); }
    }

    /// <summary>Tabla de puntos de refugio. Coordenadas aproximadas sin verificar en juego: ajustar o añadir filas aquí (los interiores nuevos pueden sumarse).</summary>
    internal static class RefugePointSites
    {
        public static readonly RefugePointSite[] All =
        {
            // Ciudad
            new RefugePointSite("Refugio de Los Santos", -31.7f, -1080.3f, 26.6f),
            new RefugePointSite("Almacén del puerto", 1204f, -3115f, 5.5f),
            new RefugePointSite("Garaje de La Mesa", 721f, -1070f, 22.2f),
            new RefugePointSite("Taller de Strawberry", 170f, -1560f, 29.3f),
            new RefugePointSite("Gasolinera de Davis", 265f, -1260f, 29.2f),
            new RefugePointSite("Casa de Vinewood Hills", -174f, 502f, 137.4f),
            new RefugePointSite("Nave de Cypress Flats", 1095f, -2140f, 31.5f),
            new RefugePointSite("Almacén de Elysian Island", 273f, -2970f, 5.9f),
            new RefugePointSite("Casa de Vespucci", -1150f, -1520f, 4.3f),
            new RefugePointSite("Garaje de Rancho", 480f, -1890f, 25.3f),
            // Costa
            new RefugePointSite("Faro de Chumash", -3430f, 970f, 8.3f),
            new RefugePointSite("Casa de playa de Chumash", -3185f, 1275f, 12f),
            new RefugePointSite("Gasolinera de Banham Canyon", -2555f, 2330f, 33.1f),
            new RefugePointSite("Cabaña del embarcadero de Paleto", -280f, 6630f, 7.5f),
            new RefugePointSite("Muelle de Paleto Cove", -1612f, 5260f, 3.9f),
            new RefugePointSite("Casa de Pacific Bluffs", -1950f, -470f, 11.9f),
            // Campo
            new RefugePointSite("Granja de Grapeseed", 2440f, 4980f, 46.6f),
            new RefugePointSite("Granja de Paleto", 425f, 6470f, 28.8f),
            new RefugePointSite("Gasolinera de Paleto", 160f, 6630f, 31.9f),
            new RefugePointSite("Aserradero de Paleto", -550f, 5330f, 70.5f),
            new RefugePointSite("Cabaña de Mount Gordo", 2860f, 5940f, 355f),
            new RefugePointSite("Granja de Harmony", 640f, 2780f, 41.9f),
            new RefugePointSite("Casa del lago Alamo", 1405f, 3620f, 34.9f),
            new RefugePointSite("Rancho de Grapeseed", 1895f, 4915f, 43.5f),
            // Desierto
            new RefugePointSite("Taller Mad Max (Sandy Shores)", 1985f, 3050f, 47f),
            new RefugePointSite("Gasolinera de Sandy Shores", 2005f, 3770f, 32.2f),
            new RefugePointSite("Gasolinera de Grand Senora", 1210f, 2655f, 37.8f),
            new RefugePointSite("Caravana abandonada de Grand Senora", 1740f, 3290f, 41.1f),
            new RefugePointSite("Hangar del aeródromo de Sandy", 1750f, 3270f, 41.2f),
            new RefugePointSite("Mina del desierto", 2840f, 2760f, 58f),
            new RefugePointSite("Cantera de Palmer-Taylor", 2540f, 2590f, 37.9f),
            // Montaña
            new RefugePointSite("Observatorio de Mount Chiliad", -2370f, 3200f, 32.8f),
            new RefugePointSite("Casa del monte Chiliad", -1100f, 4950f, 214f),
            new RefugePointSite("Cabaña de Raton Canyon", -1120f, 4560f, 79f),
            new RefugePointSite("Casa de Tongva Hills", -1900f, 1925f, 150f),
            new RefugePointSite("Base del monte Josiah", -1130f, 2700f, 18.8f),
            new RefugePointSite("Cabaña de Tataviam", 2500f, 1140f, 116f),
            new RefugePointSite("Torre de vigilancia de Zancudo", -2360f, 3260f, 33f),
        };
    }
}
