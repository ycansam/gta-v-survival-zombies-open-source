using System.Collections.Generic;

namespace UltimoRefugio.Config
{
    internal enum Density { Center, Urban, Town, Highway, Road, Country, Mountain, Empty }

    /// <summary>Nivel de peligro de una zona, para colorear el mapa.</summary>
    internal enum DensityLevel { None, Low, Medium, Dangerous, VeryHigh }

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

        /// <summary>Cupo de día real de un nivel (con los factores globales), la misma cifra que usa la población.</summary>
        public static int Effective(Density density) =>
            (int)System.Math.Round(Quota(density) * Multiplier * ZombieCountScale);

        /// <summary>Nivel de peligro según el cupo real: 0 nadie, hasta 15 pocos, hasta 35 medio, hasta 65 peligroso, más muy alto.</summary>
        public static DensityLevel LevelOf(int quota) =>
            quota <= 0 ? DensityLevel.None : quota <= 15 ? DensityLevel.Low : quota <= 35 ? DensityLevel.Medium
            : quota <= 65 ? DensityLevel.Dangerous : DensityLevel.VeryHigh;

        public static DensityLevel LevelOf(Density density) => LevelOf(Effective(density));

        /// <summary>Factor sobre todos los cupos (+20 % de infectados en todas partes).</summary>
        public const float Multiplier = 1.2f;

        /// <summary>Reducción única de la población total de infectados (-25 % y otro -20 % después: 0,75 x 0,80 = 0,60); afecta a cupos y grupos, y solo se aplica aquí.</summary>
        public const float ZombieReduction = 0.60f * Cut;

        /// <summary>Último recorte pedido (-35 % de infectados en todo: cupos, grupos, tope de cuerpos, nidos e interiores). Cambiar aquí.</summary>
        public const float Cut = 0.65f;

        public static int Reduced(int count) => count <= 0 ? 0 : System.Math.Max(1, (int)System.Math.Round(count * Cut));

        /// <summary>+10 % de infectados en todas partes; se aplica al final (censo, tope de la horda, civiles, nidos, asaltos e interiores).</summary>
        public const float Increase = 1.10f;

        /// <summary>Aplica <see cref="Increase"/>; <paramref name="share"/> (0..1) reparte el redondeo para no perder el 10 % en grupos pequeños.</summary>
        public static int Increased(int count, float share = 0.5f) => (int)(count * Increase + share);

        /// <summary>Factor global sobre los cupos de infectados normales (-20 % base, más la reducción), de día y de noche por igual.</summary>
        public const float ZombieCountScale = 0.80f * ZombieReduction;

        /// <summary>Tamaño de los grupos sueltos en campo y montaña.</summary>
        public const int GroupMin = 4, GroupMax = 8;

        /// <summary>De cada mil zonas de 60 m de ese nivel, cuántas tienen un grupo.</summary>
        public static int GroupsPerThousand(Density density) =>
            (int)System.Math.Round((density == Density.Country ? 30 : density == Density.Road ? 15 : density == Density.Mountain ? 25 : 0) * ZombieReduction);

        /// <summary>
        /// Las únicas zonas sin infectados (azules en depuración): las cimas, círculos pequeños de (x, y, radio).
        /// Todo lo demás que se pueda andar tiene al menos infectados sueltos.
        /// </summary>
        private static readonly (float X, float Y, float Radius)[] EmptySpots =
        {
            (450f, 5600f, 140f),    // cima del Monte Chiliad
            (2870f, 5920f, 110f),   // cima del Monte Gordo
            (-1170f, 4430f, 120f),  // cima del Monte Josiah
        };

        public static bool InEmptySpot(GTA.Math.Vector3 position)
        {
            foreach (var spot in EmptySpots)
            {
                float dx = position.X - spot.X, dy = position.Y - spot.Y;
                if (dx * dx + dy * dy <= spot.Radius * spot.Radius) return true;
            }
            return false;
        }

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
