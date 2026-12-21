using System.Linq;
using GTA.Math;

namespace UltimoRefugio.ExternalMaps
{
    /// <summary>Qué es cada colocación de un mapa externo: coche (vehículo real), fijo (estructura, vegetación) o movible.</summary>
    internal static class MapClassifier
    {
        /// <summary>Estructuras y de más de 6 m de lado o 5 m de alto se quedan fijas.</summary>
        public const float MaxSide = 6f, MaxHeight = 5f;

        private static readonly string[] CarPrefixes = { "prop_rub_carwreck_", "prop_rub_buswreck", "prop_rub_trukwreck", "prop_distantcar" };

        // Vegetación, terreno, edificios y estructuras de obra: siempre fijos, tengan las dimensiones que tengan.
        private static readonly string[] FixedPrefixes =
        {
            "prop_tree", "prop_w_r_cedar", "test_tree", "prop_bush", "prop_plant", "misc_plant", "prop_veg", "prop_weed", "prop_snow_bush",
            "prop_rus_olive", "prop_pile_dirt", "csx_", "marina_xr", "land_", "build_", "lf_house", "db_apart", "misc_", "prop_scafold",
            "prop_towercrane", "prop_dock_crane", "prop_ind_oldcrane", "prop_watertower", "prop_storagetank", "prop_billb", "prop_sub_",
            "prop_air_", "prop_conslift", "prop_rock", "prop_test_rocks", "prop_desert_iron", "hei_prop_carrier_stair", "prop_mineshaft_door",
            "apa_mp_apa_crashed", "des_", "prop_portacabin", "prop_trailer", "prop_rub_wreckage", "prop_byard_rack", "prop_railstack",
            "prop_jet_bloodsplat",
        };

        /// <summary>Clase de coche de escenario (0 turismo, 1 autobús, 2 camión) o -1 si no es un prop con forma de coche.</summary>
        public static int CarKind(string name)
        {
            if (string.IsNullOrEmpty(name) || !CarPrefixes.Any(p => name.StartsWith(p, System.StringComparison.OrdinalIgnoreCase))) return -1;
            return name.StartsWith("prop_rub_buswreck", System.StringComparison.OrdinalIgnoreCase) ? 1
                : name.StartsWith("prop_rub_trukwreck", System.StringComparison.OrdinalIgnoreCase) ? 2 : 0;
        }

        public static bool FixedByName(string name) =>
            !string.IsNullOrEmpty(name) && FixedPrefixes.Any(p => name.StartsWith(p, System.StringComparison.OrdinalIgnoreCase));

        public static bool FixedBySize(Vector3 low, Vector3 high) =>
            high.X - low.X > MaxSide || high.Y - low.Y > MaxSide || high.Z - low.Z > MaxHeight;
    }
}
