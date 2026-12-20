using System.Collections.Generic;

namespace UltimoRefugio.Config
{
    internal enum Density { Center, Urban, Town, Highway, Road, Country, Mountain, Empty }

    /// <summary>
    /// Cuántos infectados admite cada zona con nombre del juego (GET_NAME_OF_ZONE).
    /// La zona que no sale aquí es campo.
    /// </summary>
    internal static class DensitySettings
    {
        /// <summary>Cupo de día de cada nivel; unos cupo/11 por bloque de 60 m.</summary>
        public static int Quota(Density density)
        {
            switch (density)
            {
                case Density.Center: return 90;
                case Density.Urban: return 75;
                case Density.Town: return 53;
                case Density.Highway: return 30;
                case Density.Road: return 22;
                case Density.Country: return 17;
                case Density.Mountain: return 11;
                default: return 0;
            }
        }

        /// <summary>Tamaño de los grupos sueltos en campo y montaña.</summary>
        public const int GroupMin = 4, GroupMax = 8;

        /// <summary>De cada mil zonas de 60 m de ese nivel, cuántas tienen un grupo.</summary>
        public static int GroupsPerThousand(Density density) =>
            density == Density.Country ? 30 : density == Density.Road ? 15 : density == Density.Mountain ? 25 : 0;

        /// <summary>Sin ningún camino a esta distancia, la sierra alta queda vacía.</summary>
        public const float RemoteRadius = 350f;

        public static bool HighMountain(string zone) =>
            zone == "MTCHIL" || zone == "MTGORDO" || zone == "MTJOSE" || zone == "SANCHIA" || zone == "TATAMO";

        public static Density Of(string zone) => Zones.TryGetValue(zone, out var density) ? density : Density.Country;

        private static readonly Dictionary<string, Density> Zones = Build();

        private static Dictionary<string, Density> Build()
        {
            var zones = new Dictionary<string, Density>(System.StringComparer.OrdinalIgnoreCase);
            void Add(Density density, string names)
            {
                foreach (var name in names.Split(' ')) zones[name] = density;
            }

            // Centro de Los Santos.
            Add(Density.Center, "DOWNT PBOX LEGSQU SKID TEXTI KOREAT ALTA BURTON HAWICK VINE DTVINE WVINE DELPE ROCKF STRAW DAVIS");
            // Barrios, puerto, industria y aeropuerto.
            Add(Density.Urban, "AIRP BANNING BEACH CHAMH CYPRE DELBE DELSOL EAST_V EBURO ELYSIAN LMESA LOSPUER MIRR MORN MOVIE " +
                "MURRI RANCHO STAD TERMINA VCANA VESP ZP_ORT");
            // Pueblos, urbanizaciones y recintos aislados.
            Add(Density.Town, "SANDY PALETO GRAPES HARMO CHU SLAB RICHM RGLEN CHIL PBLUFF GOLF OBSERV ARMYB JAIL HUMLAB NOOSE");
            // Sierras, bosques y cañones.
            Add(Density.Mountain, "MTCHIL MTGORDO MTJOSE CMSW SANCHIA TATAMO PALHIGH PALFOR CANNY BRADP BRADT");
            return zones;
        }
    }
}
