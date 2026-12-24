namespace UltimoRefugio.Config
{
    /// <summary>Ajuste de un tipo de lámpara: probabilidades de estado, color, alcance e intensidad.</summary>
    internal sealed class LampProfile
    {
        public readonly int Dead, Faulty, R, G, B;
        public readonly float Height, Range, Intensity;
        public readonly bool Fluorescent;

        public LampProfile(int dead, int faulty, int r, int g, int b, float height, float range, float intensity, bool fluorescent = false)
        {
            Dead = dead; Faulty = faulty; R = r; G = g; B = b;
            Height = height; Range = range; Intensity = intensity; Fluorescent = fluorescent;
        }
    }

    /// <summary>Ajustes de la iluminación ambiental dinámica (farolas, lámparas, fluorescentes). Porcentajes sobre 100.</summary>
    internal static class LightingSettings
    {
        // Búsqueda: rejilla de (2*GridHalf+1)^2 puntos separados GridSpacing; cada punto pide el objeto más cercano de cada modelo.
        public const int GridHalf = 4, QueriesPerFrame = 24, RescanMs = 8000, SelectMs = 400, CacheCap = 1200;
        public const float GridSpacing = 44f, QueryRadius = 32f, RescanMoved = 40f, Forget = 300f;
        /// <summary>Luces por fotograma (cada una es un DRAW_LIGHT_WITH_RANGE): las más cercanas y, al aire libre, una por celda lejana.</summary>
        public const int NearLights = 48, FarLights = 48;
        public const float FarCell = 96f;
        public const float DrawOutdoor = 900f, DrawIndoor = 30f;
        /// <summary>Lámparas del mapa (data\luces.txt): celda del índice, alcance de las luces de pared y dedupe con las escaneadas.</summary>
        public const string MapFile = "luces.txt";
        public const float MapCell = 64f, MapWallReach = 60f, MapDedupe = 3f;
        /// <summary>Luz lejana: pasada FarFrom el alcance e intensidad crecen con la distancia (punto luminoso) y solo hay apagón o encendido.</summary>
        public const float FarFrom = 120f, FarRangeDiv = 220f, FarRangeMax = 4f, FarIntensity = 1.5f;
        /// <summary>Zonas oscuras: celdas de ZoneCell metros donde ninguna lámpara funciona.</summary>
        public const float ZoneCell = 45f;
        public const int DarkZonePercent = 14;
        /// <summary>Averiadas: ventanas de duración variable con apagón, ráfaga de parpadeo o luz estable con pequeñas oscilaciones.</summary>
        public const int OutagePercent = 18, BurstPercent = 42, WindowMinMs = 2500, WindowSpanMs = 3500;
        public const int SlotMs = 80, FluorSlotMs = 45, BurstOnPercent = 48, FluorBurstOnPercent = 58;
        /// <summary>Buenas: oscilación de intensidad y bajada breve ocasional.</summary>
        public const float Wobble = 0.05f, SagLevel = 0.55f;
        public const int SagPercent = 3;
        /// <summary>Horas (con decimales) de encendido y apagado de las luces de calle; las de interior no dependen del día.</summary>
        public const float DuskStart = 18f, DuskFull = 20f, DawnStart = 5.5f, DawnEnd = 7f;
        public const float IndoorDayFactor = 0.8f;

        public static readonly LampProfile Street = new LampProfile(26, 8, 255, 196, 120, 7.2f, 26f, 2.8f);
        public static readonly LampProfile StreetWhite = new LampProfile(26, 8, 225, 235, 255, 7.2f, 26f, 2.6f);
        public static readonly LampProfile Signal = new LampProfile(55, 5, 255, 170, 70, 5.0f, 6f, 1.0f);
        public static readonly LampProfile ExteriorWall = new LampProfile(35, 8, 255, 205, 140, 0.4f, 8f, 1.5f);

        /// <summary>Lámpara de pared o techo dentro de un interior, según su tipo en el registro MLO.</summary>
        public static LampProfile Interior(string type)
        {
            switch (type)
            {
                case "hospital": return new LampProfile(15, 11, 220, 240, 255, 0.3f, 8f, 1.9f, true);
                case "comisaria": return new LampProfile(20, 10, 225, 240, 255, 0.3f, 8f, 1.8f, true);
                case "tienda":
                case "supermercado": return new LampProfile(28, 10, 235, 245, 255, 0.3f, 8f, 1.7f, true);
                case "oficina":
                case "gobierno": return new LampProfile(25, 10, 235, 240, 255, 0.3f, 8f, 1.7f, true);
                case "almacen":
                case "taller":
                case "garaje": return new LampProfile(40, 9, 240, 235, 210, 0.3f, 9f, 1.6f, true);
                case "vivienda":
                case "motel":
                case "bar": return new LampProfile(35, 6, 255, 200, 130, 0.3f, 6.5f, 1.4f);
                default: return new LampProfile(35, 8, 255, 215, 160, 0.3f, 7f, 1.5f);
            }
        }
    }
}
