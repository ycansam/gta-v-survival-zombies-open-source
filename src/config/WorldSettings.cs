using System.Linq;
using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>Puntos calientes y cortes. Coordenadas aproximadas.</summary>
    internal static class WorldSettings
    {
        public const int HotspotBonus = 40;
        public const float HotspotRadius = 120f;
        public const float SceneLoadRadius = 380f;
        // Cortes sin guarnición en accesos y avenidas.
        public static readonly Vector3[] Roadblocks =
        {
            new Vector3(-1420f, -760f, 23f), new Vector3(-650f, -640f, 32f), new Vector3(400f, -620f, 29f),
            new Vector3(800f, -1000f, 26f), new Vector3(-330f, -1450f, 31f), new Vector3(1150f, -350f, 68f),
            new Vector3(-550f, 260f, 83f), new Vector3(550f, 250f, 103f), new Vector3(20f, -1500f, 29f),
        };

        public static readonly Vector3[] Hotspots = new[]
        {
            new Vector3(215f, -920f, 30f),    // Legion Square
            new Vector3(300f, -585f, 43f),    // Hospital Pillbox
            new Vector3(430f, -980f, 30f),    // Comisaría de Mission Row
            new Vector3(-1200f, -1500f, 4f),  // Playa de Vespucci
            new Vector3(290f, 180f, 104f),    // Vinewood
            new Vector3(100f, -1940f, 21f),   // Davis
            new Vector3(-1040f, -2740f, 14f), // Aeropuerto
            new Vector3(1850f, 3690f, 34f),   // Sandy Shores
        }.Concat(BunkerSites.All.Select(b => b.Position)).ToArray(); // los búnkeres también atraen infectados
    }
}
