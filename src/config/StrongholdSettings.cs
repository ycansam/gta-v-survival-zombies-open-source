using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>Las dos grandes zonas seguras, enfrentadas entre sí.</summary>
    internal static class StrongholdSettings
    {
        public const float Radius = 60f, Show = 200f, Forget = 300f;
        public const int Guards = 22, Residents = 4;

        /// <summary>Murallas guardadas de sitios que se han abandonado.</summary>
        public static readonly string[] Retired = { "muralla1145;180" };

        internal sealed class Stronghold
        {
            public string Name;
            public Vector3 Center;
            public bool Army;
        }

        public static readonly Stronghold[] All =
        {
            new Stronghold { Name = "La Plaza (la Guardia)", Center = new Vector3(195f, -933f, 30f), Army = true },
            new Stronghold { Name = "El Aeródromo (los Libres)", Center = new Vector3(1600f, 3215f, 41f), Army = false },
        };
    }
}
