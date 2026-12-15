using UltimoRefugio.Camps;
using static UltimoRefugio.Rivals.Settlement.Blueprint;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>Los puestos de la calle mayor.</summary>
    internal static class StandBlueprints
    {
        private const string Waiting = "WORLD_HUMAN_STAND_IMPATIENT";

        private static Blueprint Make(string name, Post post, params Piece[] pieces) => new Blueprint
        {
            Name = name, Pieces = pieces, Posts = post == null ? new Post[0] : new[] { post },
        };

        public static Blueprint Hamburguesas() => Make("hamburguesas",
            Post.Vendor(0f, -1.4f, "s_m_m_linecook", Waiting, Stall.Comida, 0f, 1.7f),
            P("prop_burgerstand_01", 0f, 0f), P("prop_gascyl_01a", -1.9f, -1f), P("prop_table_03", 3.2f, 1.2f),
            P("prop_chair_01a", 3.2f, 2.1f, 180f), P("prop_chair_01a", 4.1f, 1.2f, 90f));

        public static Blueprint Fideos() => Make("fideos",
            Post.Vendor(0f, -1.4f, "a_m_m_eastsa_01", Waiting, Stall.Comida, 0f, 1.7f),
            P("prop_ff_noodle_01", 0f, 0f), P("prop_ven_market_stool", -1.2f, 1.5f), P("prop_ven_market_stool", 1.2f, 1.5f),
            P("prop_cs_cardbox_01", 1.9f, -1f, 15f), P("prop_parasol_03", -2.6f, 0.2f));

        public static Blueprint Bar()
        {
            var plan = Make("bar",
            Post.Vendor(0f, -0.6f, "a_m_m_salton_01", "WORLD_HUMAN_HANG_OUT_STREET", Stall.Bar, 0.8f, 1.9f),
            P("prop_gazebo_03", 0f, 0f), P("prop_table_04", -0.9f, 0.7f), P("prop_tv_flat_01", -0.9f, 0.7f, 180f, Fit.Atop),
            P("prop_table_04", 0.9f, 0.7f), P("prop_watercrate_01", 2.4f, -1.3f), P("prop_crate_11e", -2.4f, -1.3f),
            P("prop_ven_market_stool", -1.6f, 1.9f), P("prop_ven_market_stool", -0.4f, 1.9f),
            P("prop_rub_couch01", 3.8f, 1.2f, 90f), P("prop_worklight_03b", -3.2f, -1f, 30f));
            plan.Glows = new[] { (0f, 0f, 2.6f, Glow.Bulb) };
            return plan;
        }

        public static Blueprint Perritos() => Make("perritos",
            Post.Vendor(0f, -1.3f, "a_f_m_fatwhite_01", Waiting, Stall.Comida, 0f, 1.6f),
            P("prop_hotdogstand_01", 0f, 0f), P("prop_bench_01a", 2.8f, 0.6f), P("prop_bucket_01a", -1.7f, -0.8f));

        public static Blueprint Fruteria() => Make("frutería",
            Post.Vendor(0f, -1.5f, "a_f_m_salton_01", Waiting, Stall.Verduras, 0f, 1.7f),
            P("prop_fruitstand_b", 0f, 0f), P("prop_parasol_02", -2f, -0.4f), P("prop_box_wood01a", -2.4f, 1f, 20f),
            P("prop_fruit_stand_01", 2.6f, 1f), P("prop_boxpile_07d", 2.6f, -1.2f));

        public static Blueprint Parrilla() => Make("parrilla",
            Post.Vendor(0f, -1.2f, "a_m_m_hillbilly_02", "WORLD_HUMAN_STAND_FIRE", Stall.Comida, 0f, 1.6f),
            P("prop_gazebo_02", 0.8f, 0.2f), P("prop_bbq_5", 0f, 0f), P("prop_table_06", 2.2f, 0.6f),
            P("prop_chair_01a", 2.2f, 1.5f, 180f), P("prop_barrel_02a", -1.8f, -0.9f));

        public static Blueprint Cartones() => Make("trueque",
            Post.Vendor(0f, -1.3f, "a_m_m_tramp_01", Waiting, Stall.Trueque, 0f, 1.6f),
            P("prop_ven_market_table1", 0f, 0f), P("prop_cs_cardbox_01", -0.4f, 0f, 0f, Fit.Atop),
            P("prop_beggers_sign_01", 1.7f, 0.8f), P("prop_skid_box_01", -2.2f, -0.6f), P("prop_skid_chair_01", 1.6f, -1.2f));

        public static Blueprint Pozo() => Make("pozo", null,
            P("prop_watercrate_01", -1f, 0f), P("prop_watercrate_01", 1f, 0f), P("prop_bucket_01a", 0f, 1.2f),
            P("prop_barrel_02a", 2.4f, -0.4f), P("prop_bucket_01a", -2.2f, 0.9f));

    }
}
