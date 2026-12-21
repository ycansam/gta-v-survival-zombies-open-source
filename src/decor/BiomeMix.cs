using System;

namespace UltimoRefugio.Decor
{
    /// <summary>Qué tipo de planta toca en cada bioma (porcentajes por tipo); el modelo concreto lo elige DecorModels según el bioma.</summary>
    internal static class BiomeMix
    {
        /// <summary>Hierba, arbustos y árboles en manchas de flora (parques y bordes de calle).</summary>
        public static DecorKind Flora(Biome biome, Random r)
        {
            // Hierba, arbusto, árbol, maleza; el resto es enredadera.
            int g, b, t, w;
            switch (biome)
            {
                case Biome.Desert: g = 25; b = 45; t = 12; w = 18; break;
                case Biome.Forest: g = 25; b = 20; t = 40; w = 15; break;
                case Biome.Mountain: g = 25; b = 25; t = 40; w = 10; break;
                case Biome.Coast: g = 30; b = 20; t = 35; w = 15; break;
                case Biome.Farm: g = 50; b = 12; t = 18; w = 20; break;
                case Biome.Urban: g = 35; b = 15; t = 10; w = 35; break;
                default: g = 48; b = 22; t = 22; w = 5; break;
            }
            int v = r.Next(100);
            return v < g ? DecorKind.Grass : v < g + b ? DecorKind.Bush : v < g + b + t ? DecorKind.Tree : v < g + b + t + w ? DecorKind.Weed : DecorKind.Vine;
        }

        /// <summary>Praderas: hierba, maleza y matas bajas.</summary>
        public static DecorKind Meadow(Biome biome, Random r)
        {
            int g, w;
            switch (biome)
            {
                case Biome.Desert: g = 40; w = 25; break;
                case Biome.Forest: g = 55; w = 30; break;
                case Biome.Mountain: g = 55; w = 25; break;
                case Biome.Coast: g = 55; w = 25; break;
                case Biome.Farm: g = 55; w = 35; break;
                case Biome.Residential: g = 78; w = 14; break;
                case Biome.Urban: g = 68; w = 32; break;
                default: g = 82; w = 18; break;
            }
            int v = r.Next(100);
            return v < g ? DecorKind.Grass : v < g + w ? DecorKind.Weed : DecorKind.Bush;
        }

        /// <summary>Arcenes de autopistas y pistas.</summary>
        public static DecorKind Shoulder(Biome biome, Random r)
        {
            int g = biome == Biome.Desert ? 35 : 55, w = 30;
            int v = r.Next(100);
            return v < g ? DecorKind.Grass : v < g + w ? DecorKind.Weed : DecorKind.Bush;
        }
    }
}
