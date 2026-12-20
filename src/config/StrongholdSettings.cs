using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>Las dos grandes zonas seguras, enfrentadas entre sí.</summary>
    internal static class StrongholdSettings
    {
        public const float Radius = 60f, Show = 200f, Forget = 300f;
        public const int Guards = 22, Residents = 4;

        /// <summary>Murallas guardadas de sitios que se han abandonado.</summary>
        public static readonly string[] Retired = { "muralla1145;180", "muralla195;-933" };

        /// <summary>
        /// Emplazamientos posibles de La Plaza, en orden de preferencia: grandes explanadas llanas de Los Santos
        /// (coordenadas aproximadas; el mod mide el desnivel en vivo y se queda con el primero que sirva).
        /// </summary>
        public static readonly (string Name, Vector3 At)[] PlazaCandidates =
        {
            ("explanada industrial de La Mesa", new Vector3(900f, -1250f, 26f)),
            ("solares de Rancho", new Vector3(430f, -1620f, 29f)),
            ("Cypress Flats", new Vector3(800f, -2250f, 30f)),
            ("explanada de Elysian Island", new Vector3(1120f, -3030f, 6f)),
        };

        internal sealed class Stronghold
        {
            public string Name;
            // La Plaza lo cambia una vez medido su emplazamiento.
            public Vector3 Center;
            public bool Army;
        }

        public static readonly Stronghold[] All =
        {
            new Stronghold { Name = "La Plaza (la Guardia)", Center = PlazaCandidates[0].At, Army = true },
            new Stronghold { Name = "El Aeródromo (los Libres)", Center = new Vector3(1600f, 3215f, 41f), Army = false },
        };
    }
}
