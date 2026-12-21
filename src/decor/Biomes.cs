using System;
using System.Collections.Generic;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Decor
{
    /// <summary>Tipo de suelo del que depende la vegetación. None = zona sin clasificar: sin filtro, comportamiento anterior.</summary>
    [Flags]
    internal enum Biome { None = 0, Desert = 1, Forest = 2, Mountain = 4, Coast = 8, Farm = 16, Residential = 32, Urban = 64, Any = 127 }

    /// <summary>Qué bioma corresponde a un punto: por nombre de zona del juego (GET_NAME_OF_ZONE) y parques, con caché por celda de 100 m.</summary>
    internal static class Biomes
    {
        private const float CellSize = 100f;
        private const int MaxCache = 30000;

        private static readonly Dictionary<(int, int), Biome> Cache = new Dictionary<(int, int), Biome>();
        private static readonly Dictionary<string, Biome> ByZone = Build();

        private static Dictionary<string, Biome> Build()
        {
            var zones = new Dictionary<string, Biome>(StringComparer.OrdinalIgnoreCase);
            void Add(Biome biome, string names)
            {
                foreach (var name in names.Split(' ')) zones[name] = biome;
            }

            Add(Biome.Desert, "DESRT SANDY ALAMO ARMYB JAIL HUMLAB RTRAK WINDF HARMO GREATC SLAB");
            Add(Biome.Forest, "PALFOR CANNY CCREAK CMSW LDAM OBSERV");
            Add(Biome.Mountain, "MTCHIL MTGORDO MTJOSE BRADP BRADT SANCHIA TATAMO PALHIGH");
            Add(Biome.Coast, "BEACH DELPE DELBE VESP VCANA PBLUFF CHU PALCOV PALETO PROCOB OCEANA ELGORL LAGO ZANCUDO");
            Add(Biome.Farm, "GRAPES TONGVAH TONGVAV NCHU GALFISH CALAFB");
            Add(Biome.Residential, "ROCKF RICHM RGLEN GOLF MIRR VINE WVINE DTVINE CHAMH DAVIS RANCHO STRAW EAST_V BURTON MORN KOREAT HORS");
            Add(Biome.Urban, "AIRP ALTA BANNING CYPRE DELSOL DOWNT EBURO ELYSIAN HAWICK LEGSQU LMESA LOSPUER MOVIE MURRI NOOSE PBOX PROL SANAND SKID STAD TERMINA TEXTI ZP_ORT");
            return zones;
        }

        /// <summary>El bioma de una zona; las zonas que no están en la tabla salen de su nivel de densidad. Vacía = None.</summary>
        public static Biome OfZone(string zone)
        {
            if (string.IsNullOrEmpty(zone)) return Biome.None;
            if (ByZone.TryGetValue(zone, out var biome)) return biome;
            switch (DensitySettings.Of(zone))
            {
                case Density.Center:
                case Density.Urban: return Biome.Urban;
                case Density.Mountain: return Biome.Mountain;
                default: return Biome.Farm;
            }
        }

        /// <summary>El bioma del punto (parques = Residential); se calcula una vez por celda de 100 m.</summary>
        public static Biome At(float x, float y)
        {
            var key = ((int)Math.Floor(x / CellSize), (int)Math.Floor(y / CellSize));
            if (Cache.TryGetValue(key, out var cached)) return cached;
            if (Cache.Count > MaxCache) Cache.Clear();
            float cx = (key.Item1 + 0.5f) * CellSize, cy = (key.Item2 + 0.5f) * CellSize;
            Biome biome;
            if (ParkZones.Contains(cx, cy)) biome = Biome.Residential;
            else biome = OfZone(Function.Call<string>(Hash.GET_NAME_OF_ZONE, cx, cy, 30f));
            Cache[key] = biome;
            return biome;
        }

        /// <summary>Solo la vegetación (y el heno de las granjas) se elige según el suelo.</summary>
        public static bool UsesBiome(DecorKind kind) =>
            kind == DecorKind.Grass || kind == DecorKind.Weed || kind == DecorKind.Bush || kind == DecorKind.Tree || kind == DecorKind.Pile;

        /// <summary>Umbral de ruido de la pradera: más alto = más escasa.</summary>
        public static float MeadowThreshold(Biome biome, bool park)
        {
            if (park) return 0.34f;
            switch (biome)
            {
                case Biome.Desert: return 0.60f;
                case Biome.Mountain: return 0.52f;
                case Biome.Coast: return 0.50f;
                case Biome.Urban: return 0.50f;
                case Biome.Forest: return 0.42f;
                case Biome.Farm: return 0.40f;
                case Biome.Residential: return 0.40f;
                default: return 0.44f;
            }
        }
    }
}
