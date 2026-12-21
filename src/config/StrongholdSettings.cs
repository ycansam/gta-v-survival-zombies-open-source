using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>La fortaleza de los Libres (zona segura) y la de la Guardia (hostil, como un territorio de bandidos).</summary>
    internal static class StrongholdSettings
    {
        public const float Radius = 60f, Show = 200f, Forget = 300f;
        public const int Guards = 22, Residents = 4;

        /// <summary>Murallas guardadas de sitios que se han abandonado.</summary>
        public static readonly string[] Retired = { "muralla1145;180", "muralla195;-933" };

        /// <summary>
        /// Emplazamientos posibles de la fortaleza de la Guardia, en orden de preferencia: llanuras abiertas y vacías,
        /// como la de los Libres (coordenadas aproximadas; el mod mide en vivo desnivel, agua y objetos alrededor).
        /// </summary>
        public static readonly (string Name, Vector3 At)[] PlazaCandidates =
        {
            ("pista de McKenzie", new Vector3(2125f, 4790f, 41f)),
            ("llanura de Harmony", new Vector3(1060f, 2680f, 40f)),
            ("desierto de Grand Senora", new Vector3(2330f, 2870f, 45f)),
            ("Cypress Flats", new Vector3(800f, -2250f, 30f)),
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
            new Stronghold { Name = "Fortaleza hostil (la Guardia)", Center = PlazaCandidates[0].At, Army = true },
            new Stronghold { Name = "El Aeródromo (los Libres)", Center = new Vector3(1600f, 3215f, 41f), Army = false },
        };
    }
}
