using System.Collections.Generic;
using GTA.Math;

namespace UltimoRefugio.Config
{
    internal enum LootKind { Comida, Medicinas, Armas, Policia, Militar, Materiales, Hospital }

    internal sealed class LootZone
    {
        public LootZone(LootKind kind, float x, float y, float z, bool indoor = false)
        {
            Indoor = indoor;
            Kind = kind;
            Position = new Vector3(x, y, z);
        }

        public LootKind Kind { get; }
        public bool Indoor { get; }
        public Vector3 Position { get; }
    }

    /// <summary>Dónde se saquea cada cosa. Coordenadas aproximadas (entradas de locales reales).</summary>
    internal static class LootSettings
    {
        public const int CratesPerZone = 9;
        public const int RefillMs = 1500000;
        public const float ShowRadius = 150f;

        // Botín exterior por celdas de 50 m (AreaLoot). Subir AreaDensity reparte más objetos por todo el mapa.
        /// <summary>Multiplicador global de densidad (1 = valor base, 2 = el doble de celdas con botín y de objetos).</summary>
        public const float AreaDensity = 1.6f;
        /// <summary>Probabilidad base de que una celda tenga botín (antes de aplicar el tipo de terreno y la densidad).</summary>
        public const float AreaCellChance = 0.55f;
        /// <summary>Tope de objetos por celda.</summary>
        public const int AreaMaxPerCell = 5;
        /// <summary>Celdas nuevas que se rellenan por pasada (tope de rendimiento).</summary>
        public const int AreaCellsPerPass = 6;
        /// <summary>Tope de objetos sueltos en el mundo; al pasarlo se olvida el más antiguo.</summary>
        public const int MaxWorldItems = 2500;

        public static readonly List<LootZone> Zones = new List<LootZone>
        {
            // Tiendas: comida y agua
            Food(25f, -1347f, 29f), Food(-47f, -1757f, 29f), Food(373f, 326f, 103f), Food(1135f, -982f, 46f),
            Food(-707f, -914f, 19f), Food(-1222f, -907f, 12f), Food(-1487f, -379f, 40f), Food(1961f, 3741f, 32f),
            Food(547f, 2671f, 42f), Food(1698f, 4924f, 42f), Food(1729f, 6414f, 35f),
            // Hospitales: medicinas
            Hosp(298f, -584f, 43f), Hosp(340f, -1396f, 32f), Hosp(-450f, -340f, 34f), Hosp(1839f, 3673f, 34f),
            Hosp(-247f, 6331f, 32f),
            // Farmacias y clínicas pequeñas
            Med(326f, -1076f, 29f), Med(-173f, 6382f, 31f), Med(1690f, 3581f, 35f), Med(-1000f, -1500f, 6f),
            // Armerías
            Gun(17f, -1113f, 29f), Gun(810f, -2157f, 29f), Gun(252f, -50f, 69f), Gun(-662f, -935f, 21f),
            Gun(-1306f, -394f, 36f), Gun(1693f, 3760f, 34f), Gun(-330f, 6083f, 31f),
            // Comisarías
            Police(441f, -982f, 30f), Police(-1096f, -845f, 19f), Police(1853f, 3689f, 34f), Police(-448f, 6014f, 31f),
            Police(360f, -1584f, 29f), Police(639f, 2f, 82f), Police(-561f, -131f, 38f), Police(825f, -1290f, 28f),
            Police(-2f, -1056f, 28f), Police(1858f, 3678f, 34f),
            // Bases militares
            Army(-2100f, 3100f, 33f), Army(-250f, -2000f, 30f), Army(500f, -3050f, 6f), Army(-1590f, 2795f, 17f),
            Army(-2180f, -350f, 13f), Army(1720f, 1350f, 86f), Army(2050f, 3000f, 45f),
            // Ferreterías y desguaces: materiales y garrafas
            Parts(2747f, 3472f, 55f), Parts(45f, -1750f, 29f), Parts(-465f, -1700f, 19f), Parts(2340f, 3050f, 48f),
            Parts(1200f, -1280f, 35f),
        };

        private static LootZone Food(float x, float y, float z) => new LootZone(LootKind.Comida, x, y, z);
        private static LootZone Hosp(float x, float y, float z) => new LootZone(LootKind.Hospital, x, y, z);
        private static LootZone Med(float x, float y, float z) => new LootZone(LootKind.Medicinas, x, y, z);
        private static LootZone Gun(float x, float y, float z) => new LootZone(LootKind.Armas, x, y, z);
        private static LootZone Police(float x, float y, float z) => new LootZone(LootKind.Policia, x, y, z);
        private static LootZone Army(float x, float y, float z) => new LootZone(LootKind.Militar, x, y, z);
        private static LootZone Parts(float x, float y, float z) => new LootZone(LootKind.Materiales, x, y, z);
    }
}
