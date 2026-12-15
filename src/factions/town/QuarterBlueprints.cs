using UltimoRefugio.Camps;
using static UltimoRefugio.Rivals.Settlement.Blueprint;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>El mando, las chabolas, la huerta y los oficios.</summary>
    internal static class QuarterBlueprints
    {
        private static Blueprint Make(string name, params Piece[] pieces) => new Blueprint { Name = name, Pieces = pieces };

        public static Blueprint Mando(bool army)
        {
            var plan = army ? Make("puesto de mando",
                    P("prop_portacabin01", 0f, 0f, 0f, Fit.Long), P("prop_aerial_01a", -2.5f, -2.8f),
                    P("prop_generator_01a", 1.5f, -2.8f), P("prop_table_03", 0f, 3.2f),
                    P("prop_monitor_01a", 0f, 3.2f, 180f, Fit.Atop), P("prop_air_sechut_01", 6f, 3.4f),
                    P("prop_mil_crate_01", -5f, 3f, 10f), P("prop_box_ammo04a", -5f, 3f, 10f, Fit.Atop),
                    P("prop_flag_us", -3.6f, 5.2f), P("prop_flag_ls", 3.6f, 5.2f), P("prop_worklight_03b", 4.6f, 5.4f))
                : Make("ayuntamiento",
                    P("prop_container_02a", 0f, 0f, 0f, Fit.Long), P("prop_barrel_02a", -2.5f, -2.8f),
                    P("prop_generator_01a", 1.5f, -2.8f), P("prop_gazebo_02", 0f, 3.4f), P("prop_table_04", 0f, 3.4f),
                    P("prop_tv_flat_01", 0f, 3.4f, 180f, Fit.Atop), P("prop_rub_couch01", -4.6f, 3.2f, -90f),
                    P("prop_box_wood01a", 4.6f, 3f, 15f), P("prop_flag_sa", -3.6f, 5.6f), P("prop_flag_sa", 3.6f, 5.6f),
                    P("prop_worklight_03b", 4.6f, 5.6f));
            plan.Glows = new[] { (0f, 4.6f, 4f, army ? Glow.Flood : Glow.Bulb) };
            string guard = army ? "s_m_y_marine_03" : "g_m_y_lost_02";
            plan.Posts = new[]
            {
                new Post { Role = Role.Leader, Y = army ? 2.2f : 2.4f },
                new Post { Role = Role.Escort, X = -2.3f, Y = 4.4f, Model = guard, Activity = "WORLD_HUMAN_GUARD_STAND" },
                new Post { Role = Role.Escort, X = 2.3f, Y = 4.4f, Model = guard, Activity = "WORLD_HUMAN_GUARD_STAND" },
            };
            return plan;
        }

        public static Blueprint ChabolaB()
        {
            var plan = Make("chabola de lona", P("prop_skid_tent_01b", 0f, 0f), P("prop_pallet_02a", -2.3f, 0f, 90f),
                P("prop_pallet_02a", 2.3f, 0f, 90f), P("prop_cs_cardbox_01", 1.5f, 2.2f, 10f),
                P("prop_skid_chair_01", -1.2f, 2.4f));
            plan.Beds = new[] { (0f, 0f, 0f) };
            return plan;
        }

        public static Blueprint ChabolaC()
        {
            var plan = Make("caseta", P("prop_parking_hut_2", 0f, 0f), P("prop_skid_box_02", 1.9f, -0.3f),
                P("prop_barrel_02a", 1.9f, 1.4f));
            plan.Beds = new[] { (-2f, 0.6f, 0f) };
            return plan;
        }

        public static Blueprint Tienda(string tent)
        {
            var plan = Make("tienda", P(tent, 0f, 0f), P("prop_skid_chair_01", 1.9f, 1.9f, -20f),
                P("prop_cs_cardbox_01", -1.9f, 1.7f));
            plan.Beds = new[] { (-0.6f, 0f, 0f), (0.6f, 0f, 0f) };
            return plan;
        }

        public static Blueprint Hoguera(bool music)
        {
            var plan = Make("hoguera", P("prop_beach_fire", 0f, 0f), P("prop_bench_09", 0f, 3f, 180f),
                P("prop_bench_01a", -3f, 0f, -90f), P("prop_bench_01a", 3f, 0f, 90f), P("prop_skid_chair_01", 0f, -3f));
            plan.Hearth = true;
            plan.Glows = new[] { (0f, 0f, 0.8f, Glow.Fire) };
            if (music) plan.Posts = new[]
                { Kit.Worker(0f, 2.2f, 180f, "a_m_o_tramp_01", "WORLD_HUMAN_MUSICIAN").Sleeping(3f, 3f) };
            return plan;
        }

        public static Blueprint Huerto()
        {
            var plan = Make("huerto",
                P("prop_veg_crop_01", -3f, -2f), P("prop_veg_crop_02", 0f, -2f), P("prop_veg_crop_03_pump", 3f, -2f),
                P("prop_veg_crop_02", -3f, 1f), P("prop_veg_crop_01", 0f, 1f), P("prop_veg_crop_03_pump", 3f, 1f),
                P("prop_veg_corn_01", -3f, 4f), P("prop_veg_corn_01", 0f, 4f), P("prop_veg_corn_01", 3f, 4f),
                P("prop_wheelbarrow01a", 5.4f, 0.2f, 30f), P("prop_bucket_01a", 5.2f, 2.2f),
                P("prop_watercrate_01", -5.4f, 0.2f), P("prop_pallet_02a", -5.4f, 2.6f));
            plan.Posts = new[]
            {
                new Post { Role = Role.Worker, X = 1.5f, Y = -0.5f, Model = "a_m_m_farmer_01",
                    Activity = "WORLD_HUMAN_GARDENER_PLANT" }.Sleeping(-5.4f, -2.2f),
            };
            return plan;
        }

        public static Blueprint Deposito(bool army)
        {
            var plan = Make("depósito de agua",
                P(army ? "prop_air_watertank1" : "prop_watertower01", 0f, 0f), P("prop_watercrate_01", 4.2f, -0.6f),
                P("prop_watercrate_01", 4.2f, 0.8f), P("prop_bucket_01a", -3f, 1.6f), P("prop_barrel_02a", -3f, -1f));
            if (!army) plan.Posts = new[]
                { Kit.Worker(-3f, 2f, 0f, "a_f_m_tramp_01", "WORLD_HUMAN_BUM_WASH").Sleeping(-4f, 3f) };
            return plan;
        }

        public static Blueprint Letrinas() => Make("letrinas",
            P("prop_portaloo_01a", -1.6f, 0f), P("prop_portaloo_01a", 0f, 0f), P("prop_portaloo_01a", 1.6f, 0f));

        public static Blueprint Almacen(bool army, string container)
        {
            var plan = army
                ? Make("almacén", P(container, 0f, -1.2f, 0f, Fit.Long), P("prop_mil_crate_01", -2.6f, 1.2f),
                    P("prop_mil_crate_01", -1.2f, 1.2f, 10f), P("prop_box_ammo04a", -1.2f, 1.2f, 10f, Fit.Atop),
                    P("prop_pallet_02a", 1.6f, 1.4f), P("prop_boxpile_07d", 3.6f, 1.2f), P("prop_worklight_03b", 5f, 1.8f, -20f))
                : Make("almacén", P(container, 0f, -1.2f, 0f, Fit.Long), P("prop_skid_box_05", -2.6f, 1.2f),
                    P("prop_skid_box_07", -1f, 1.3f), P("prop_crate_11e", 1.4f, 1.3f), P("prop_boxpile_07d", 3.6f, 1.2f),
                    P("prop_gascyl_01a", 5f, 1.4f));
            plan.Posts = new[] { Kit.Worker(0f, 2.2f, 0f, army ? "s_m_y_armymech_01" : "a_m_m_hillbilly_01",
                "WORLD_HUMAN_CLIPBOARD").Sleeping(-3f, 3f) };
            return plan;
        }

        public static Blueprint Taller(string container)
        {
            var plan = Make("taller", P(container, 0f, -2.2f, 0f, Fit.Long), P("prop_toolchest_01", -2f, 0.8f),
                P("gr_prop_gr_bench_01a", 1f, 0.6f), P("prop_gascyl_01a", 2.6f, 1.2f), P("prop_generator_01a", 4f, 0.4f),
                P("prop_skid_box_03", -4f, 0.9f), P("prop_wheelbarrow01a", -2.6f, 3.2f, 40f),
                P("prop_pallet_02a", -4.6f, 3.4f, 15f), P("prop_worklight_03b", -5.2f, 2.2f, 30f));
            plan.Glows = new[] { (-5.2f, 2.2f, 2.8f, Glow.Flood) };
            plan.Posts = new[]
            {
                Post.Vendor(1f, -0.3f, "s_m_m_autoshop_02", "WORLD_HUMAN_HAMMERING", Stall.Chatarra, 1f, 1.9f)
                    .Sleeping(3.2f, 2.8f),
            };
            return plan;
        }

        public static Blueprint Clinica()
        {
            var plan = Make("clínica", P("prop_portacabin01", 0f, -0.6f, 0f, Fit.Long), P("prop_gazebo_01", -1.2f, 3.4f),
                P("v_med_emptybed", -2.2f, 3.4f), P("v_med_emptybed", -0.2f, 3.4f), P("prop_table_03", 2.8f, 2.6f),
                P("prop_ld_health_pack", 2.8f, 2.6f, 0f, Fit.Atop), P("prop_bench_01a", 4.4f, 4.4f));
            plan.Glows = new[] { (-1.2f, 3.4f, 2.4f, Glow.Bulb) };
            plan.Posts = new[]
            {
                Post.Vendor(2.8f, 1.6f, "s_f_y_scrubs_01", "WORLD_HUMAN_CLIPBOARD", Stall.Farmacia, 2.8f, 3.6f)
                    .Sleeping(4.8f, 1.8f),
            };
            return plan;
        }

        public static Blueprint Armeria(bool army, string container)
        {
            string crate = army ? "prop_mil_crate_01" : "prop_box_wood01a";
            var plan = Make("armería", P(container, 0f, -2.2f, 0f, Fit.Long), P("prop_table_04", 0f, 0.6f),
                P("prop_box_ammo04a", 0f, 0.6f, 0f, Fit.Atop), P(crate, -2.4f, 0.4f), P(crate, 2.4f, 0.4f, 10f),
                P("prop_box_ammo04a", 2.4f, 0.4f, 10f, Fit.Atop));
            plan.Posts = new[]
            {
                Post.Vendor(0f, -0.4f, army ? "s_m_y_marine_01" : "s_m_y_ammucity_01", "WORLD_HUMAN_STAND_IMPATIENT",
                    Stall.Armas, 0f, 1.8f).Sleeping(4.2f, 1.6f),
            };
            return plan;
        }
    }
}
