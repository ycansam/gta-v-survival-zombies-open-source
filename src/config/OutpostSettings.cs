using GTA.Math;

namespace UltimoRefugio.Config
{
    internal sealed class Outpost
    {
        public Outpost(string name, bool military, float x, float y, float z, bool checkpoint = false,
            Tier tier = Tier.Control)
        {
            Tier = tier;
            Checkpoint = checkpoint;
            Name = name;
            Military = military;
            Position = new Vector3(x, y, z);
        }

        public string Name { get; }
        public bool Military { get; }
        public bool Checkpoint { get; }
        public Tier Tier { get; }
        public Vector3 Position { get; }
    }

    /// <summary>Bases militares y campamentos civiles. Coordenadas aproximadas.</summary>
    internal static class OutpostSettings
    {
        public const int CivilSize = 4;
        public const int MilitarySize = 10;
        public const int CheckpointSize = 6;
        public const float NoSpawnRadius = 45f;
        public const float PerimeterRadius = 18f;
        public const float RefugeesDistance = 45f;
        // El suelo se pide con antelación (SettlementStreamer): la gente aparece desde lejos, congelada hasta que se acerca el jugador.
        public const float PeopleRadius = 300f;

        public static readonly Outpost[] All =
        {
            new Outpost("Base militar: Fort Zancudo", true, -1590f, 2795f, 17f, false, Tier.Fortaleza),
            new Outpost("Base militar: pistas de Zancudo", true, -2100f, 3100f, 33f, false, Tier.Aerodromo),
            new Outpost("Base militar: estadio", true, -250f, -2000f, 30f, false, Tier.Base),
            new Outpost("Base militar: puerto", true, 500f, -3050f, 6f, false, Tier.Base),
            // Salidas de la ciudad
            new Outpost("Control militar: costa oeste", true, -2180f, -350f, 13f, true),
            new Outpost("Control militar: autopista norte", true, 1720f, 1350f, 86f, true),
            new Outpost("Control militar: autopista este", true, 2540f, 380f, 108f, true),
            new Outpost("Control militar: colinas", true, -1890f, 790f, 139f, true),
            new Outpost("Control militar: Sandy Shores", true, 2050f, 3000f, 45f, true),
            new Outpost("Campamento del centro", false, -75f, -820f, 36f),
            new Outpost("Campamento del desierto", false, 1390f, 3610f, 35f),
            new Outpost("Campamento de Paleto", false, -440f, 6020f, 31f),
            new Outpost("Campamento de Del Perro", false, -1150f, -520f, 33f),
        };
    }
}
