namespace UltimoRefugio.Scenario
{
    /// <summary>Piezas con las que se levanta un tramo de muro.</summary>
    internal static class WallStyle
    {
        public static readonly string[] Concrete = { "prop_barier_conc_05c", "prop_barier_conc_02a", "prop_mp_conc_barrier_01" };
        public static readonly string[] Containers = { "prop_container_01a", "prop_container_03a", "prop_container_05a" };
        public static readonly string[] Hesco = { "prop_mb_hesco_06", "prop_mb_sandblock_02", "prop_mb_hesco_06", "prop_mb_sandblock_01" };
        public static readonly string[] Wrecks =
            { "prop_rub_carwreck_2", "prop_rub_carwreck_3", "prop_rub_buswreck_06", "prop_rub_carwreck_5", "prop_rub_trukwreck_2" };
        public static readonly string[] Scrap =
            { "prop_skip_01a", "prop_pallet_pile_01", "prop_dumpster_01a", "prop_rub_carwreck_3", "prop_tyre_wall_05" };

        public static readonly string[] Cars =
            { "prop_rub_carwreck_2", "prop_rub_carwreck_3", "prop_rub_carwreck_5", "prop_rub_carwreck_7", "prop_rub_carwreck_8" };

        /// <summary>Segunda fila por fuera: trastos cogidos de cualquier sitio.</summary>
        public static readonly string[] Debris =
        {
            "prop_tyre_wall_05", "prop_pallet_pile_01", "prop_dumpster_01a", "prop_rub_tyre_01", "prop_rub_couch01",
            "prop_pallet_pile_02", "prop_rub_cabinet01", "prop_tyre_wall_03", "prop_dumpster_02a", "prop_conc_blocks01a",
        };

        public static readonly string[][] Military = { Containers, Concrete, Hesco, Wrecks };
        public static readonly string[][] Civil = { Wrecks, Scrap, Concrete, Scrap };
    }
}
