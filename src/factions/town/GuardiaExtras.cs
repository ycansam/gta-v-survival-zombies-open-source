using static UltimoRefugio.Rivals.Settlement.Blueprint;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>
    /// Edificios solo de la Guardia que dan aspecto de puesto militar: controles, parque móvil, transmisiones,
    /// cuartel de tiendas, polvorín y cocina de campaña. Un modelo que no exista se omite.
    /// </summary>
    internal static class GuardiaExtras
    {
        private const string Sand = "prop_mb_sandblock_01", Crate1 = "prop_mil_crate_01", Crate2 = "prop_mil_crate_02";

        public static Blueprint Control()
        {
            var plan = Kit.Make("control de vehículos", P("prop_barier_conc_02a", -2.8f, 0f), P("prop_barier_conc_02a", 2.8f, 0f),
                P("prop_barrier_work05", 0f, 2.4f, 90f), P("prop_mp_cone_02", -1.2f, 3.4f), P("prop_mp_cone_02", 1.2f, 3.4f),
                P("prop_worklight_03b", 0f, -1.6f, 180f), P(Sand, -4.2f, 0.6f), P(Sand, 4.2f, 0.6f));
            plan.Glows = new[] { (0f, -1.6f, 3f, Glow.Flood) };
            return plan;
        }

        public static Blueprint ParqueMovil()
        {
            var plan = Kit.Make("parque móvil", P("prop_military_pickup_01", -3f, 0f, 90f), P("prop_military_pickup_01", 3.2f, 0f, 90f),
                P("prop_pallet_pile_01", 0f, -3.5f), P("prop_generator_03a", -4.5f, -3f, 20f), P("prop_jerrycan_01a", -1.5f, -3.4f),
                P("prop_jerrycan_01a", -0.9f, -3.9f, 30f), P("prop_barrel_01a", 4f, -3.4f), P("prop_barrel_01a", 4.8f, -2.8f),
                P("prop_tool_box_01", 1.6f, -3.2f, 15f), P("prop_barrier_work06a", 0f, 4.2f, 90f));
            plan.Posts = new[] { Kit.Worker(1f, -1.8f, 0f, "s_m_y_armymech_01", "WORLD_HUMAN_CLIPBOARD").Sleeping(1f, -5.5f) };
            return plan;
        }

        public static Blueprint Transmisiones()
        {
            var plan = Kit.Make("puesto de transmisiones", P("prop_gazebo_02", 0f, 0f), P("prop_aerial_01a", 3.2f, -1.4f),
                P("prop_aerial_01a", -3.2f, -1.4f), P("prop_generator_01a", 2.4f, 2.6f, 200f), P("prop_table_03", 0f, 0.4f),
                P("prop_skid_chair_01", 0.8f, 2f, 160f), P(Crate1, -2.4f, 2.6f, 25f), P(Sand, -3.4f, 1.2f), P(Sand, 3.4f, 1.6f));
            plan.Glows = new[] { (0f, 0f, 3f, Glow.Flood) };
            plan.Posts = new[] { Kit.Worker(-0.2f, 2f, 0f, "s_m_y_marine_01", "WORLD_HUMAN_CLIPBOARD").Sleeping(-2f, 4.4f) };
            return plan;
        }

        public static Blueprint CuartelTiendas()
        {
            var plan = Kit.Make("cuartel de tiendas", P("prop_skid_tent_01", -4.2f, 0f), P("prop_skid_tent_01", 0f, 0f),
                P("prop_skid_tent_01", 4.2f, 0f), P("prop_flag_us", 0f, 4f), P("prop_bench_01a", -3f, 3.2f, 170f),
                P("prop_bench_01a", 3f, 3.2f, 190f), P(Crate2, 0f, -3.4f, 5f), P("prop_barrel_02a", -5.4f, -2.4f));
            plan.Beds = new[] { (-4.8f, 0f, 0f), (-3.6f, 0f, 0f), (-0.6f, 0f, 0f), (0.6f, 0f, 0f), (3.6f, 0f, 0f), (4.8f, 0f, 0f) };
            return plan;
        }

        public static Blueprint Polvorin()
        {
            var plan = Kit.Make("polvorín", P(Sand, -2.4f, -2.4f), P(Sand, 2.4f, -2.4f), P(Sand, -2.4f, 2.4f), P(Sand, 2.4f, 2.4f),
                P(Crate1, -0.7f, -0.6f, 10f), P(Crate1, 0.8f, 0.6f, -20f), P(Crate2, 0.6f, -0.9f, 35f), P("prop_box_ammo01a", -0.8f, 0.9f),
                P("prop_pallet_pile_01", 0f, 0f));
            return plan;
        }

        public static Blueprint CocinaDeCampana()
        {
            var plan = Kit.Make("cocina de campaña", P("prop_gazebo_01", 0f, 0f), P("prop_bbq_3", 0.8f, -0.4f, 90f),
                P("prop_table_03", -1.2f, 0.8f), P("prop_cooler_01", -2.6f, -1.6f), P("prop_gas_tank_01a", 2.2f, -1.8f),
                P("prop_bench_01a", 0f, 3.2f, 180f), P("prop_rub_cardpile_01", 3f, 1.4f));
            plan.Posts = new[] { Kit.Worker(1.4f, 1.4f, 180f, "s_m_m_linecook", "WORLD_HUMAN_HANG_OUT_STREET").Sleeping(-3f, 3.4f) };
            return plan;
        }
    }
}
