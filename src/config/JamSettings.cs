using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>Carreteras colapsadas. Cada punto se ajusta a la autopista más cercana.</summary>
    internal static class JamSettings
    {
        /// <summary>Metros de cola detrás de la barricada.</summary>
        public const float Length = 220f;

        public static readonly Vector3[] Sites =
        {
            new Vector3(-420f, -530f, 25f),   // Del Perro, centro
            new Vector3(-1620f, -620f, 12f),  // Del Perro, hacia la costa
            new Vector3(250f, -1210f, 38f),   // Olympic
            new Vector3(-760f, -1760f, 29f),  // La Puerta
            new Vector3(-860f, -2110f, 9f),   // Salida del aeropuerto
            new Vector3(1060f, -1190f, 55f),  // Este de Los Santos
            new Vector3(1660f, 1210f, 84f),   // Senora, subida al norte
            new Vector3(2560f, 420f, 108f),   // Palomino
            new Vector3(2620f, 3020f, 42f),   // Senora, desierto
            new Vector3(-2640f, 2660f, 16f),  // Great Ocean, junto a Zancudo
            new Vector3(-2190f, 4420f, 40f),  // Great Ocean, hacia Paleto
            new Vector3(620f, 2700f, 41f),    // Ruta 68
        };
    }
}
