namespace UltimoRefugio.Config
{
    /// <summary>Un punto junto a una carretera donde puede andar un grupo. Coordenadas aproximadas.</summary>
    internal struct BanditSite
    {
        public BanditSite(float x, float y, float z) { X = x; Y = y; Z = z; }

        public float X { get; }
        public float Y { get; }
        public float Z { get; }
    }

    /// <summary>Puntos repartidos por Los Santos y el condado; al tomar cuerpo se ajustan al nodo de carretera más cercano.</summary>
    internal static class BanditSites
    {
        public static readonly BanditSite[] All =
        {
            // Los Santos.
            S(-1030f, -2730f, 14f), S(-700f, -2100f, 6f), S(20f, -2500f, 6f), S(800f, -2500f, 24f),
            S(1210f, -3100f, 6f), S(850f, -1750f, 29f), S(380f, -1850f, 27f), S(-50f, -1750f, 29f),
            S(1300f, -1600f, 52f), S(1150f, -900f, 52f), S(400f, -950f, 29f), S(-600f, -1200f, 18f),
            S(-1180f, -1500f, 4f), S(-1650f, -900f, 9f), S(-1850f, -350f, 49f), S(-1300f, -300f, 37f),
            S(-550f, -350f, 35f), S(250f, -350f, 45f), S(900f, -350f, 66f), S(-450f, 300f, 83f),
            S(250f, 300f, 105f), S(750f, 150f, 82f), S(-1550f, 450f, 108f), S(-700f, 850f, 215f),
            // Costa oeste y norte.
            S(-3050f, 600f, 7f), S(-2550f, 2350f, 33f), S(-2200f, 4300f, 49f), S(-1600f, 5000f, 62f),
            S(-800f, 5450f, 34f), S(-400f, 6050f, 31f), S(100f, 6550f, 31f), S(1500f, 6450f, 22f),
            S(2450f, 5750f, 45f), S(2550f, 4700f, 34f),
            // Condado de Blaine.
            S(1700f, 4750f, 42f), S(2000f, 5050f, 41f), S(1300f, 4450f, 60f), S(200f, 4450f, 56f),
            S(2450f, 4100f, 37f), S(1850f, 3900f, 33f), S(900f, 3550f, 33f), S(300f, 3450f, 35f),
            S(-250f, 2900f, 40f), S(-1100f, 2650f, 18f), S(500f, 2650f, 42f), S(1200f, 2700f, 38f),
            S(1900f, 2600f, 46f), S(2600f, 3200f, 54f), S(2550f, 2000f, 25f), S(2500f, 400f, 108f),
            S(1700f, 1300f, 85f), S(1000f, 2100f, 55f), S(100f, 1600f, 228f), S(-1500f, 2100f, 58f),
        };

        private static BanditSite S(float x, float y, float z) => new BanditSite(x, y, z);
    }
}
