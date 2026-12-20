using static UltimoRefugio.Rivals.Settlement.Blueprint;
using static UltimoRefugio.Rivals.Settlement.Kit;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>La Guardia: orden militar, sacos, hormigón y focos blancos.</summary>
    internal static class GuardiaKit
    {
        private const string Sand = "prop_mb_sandblock_01";

        public static Kit Make() => new Kit
        {
            Boxes = new[] { "prop_container_01a", "prop_container_01b", "prop_container_01h" },
            Gate = Gate, Stretch = Stretch, Bastion = Bastion, Lamp = Lamp, Booth = Booth, Tall = Tall,
            Shack = Kit.Chabola, Debris = Debris,
            Garland = () => Guirnalda("prop_scaffold_pole"),
            Shelter = () => QuarterBlueprints.Tienda("prop_skid_tent_01"),
            Tent = () => QuarterBlueprints.Tienda("prop_skid_tent_01"),
            Barrel = () => Kit.Make("bidón", P("prop_barrel_02a", 0f, 0f)),
        };

        private static Blueprint Gate()
        {
            var plan = Kit.Make("control de acceso", P("prop_fnclink_02gate6_l", -1.8f, -5.2f),
                P("prop_fnclink_02gate6_r", -1.8f, 5.2f), P("prop_worklight_04b", -3f, -6.5f), P("prop_worklight_04b", -3f, 6.5f));
            plan.Glows = new[] { (-3f, -6.5f, 4.5f, Glow.Flood), (-3f, 6.5f, 4.5f, Glow.Flood) };
            plan.Posts = new[] { Guard(-3.5f, -3.4f, "s_m_y_marine_03"), Guard(-3.5f, 3.4f, "s_m_y_marine_03") };
            return plan;
        }

        private static Blueprint Bastion(bool lookout)
        {
            var plan = Kit.Make("bastión", P("prop_container_01a", 0f, 0f, 0f, Fit.Long),
                P("prop_container_01b", 0f, 0f, 0f, Fit.Atop | Fit.Long | Fit.Lookout),
                P(Sand, -1.5f, -0.9f, 0f, Fit.Atop, 0f, 1), P(Sand, 1.5f, -0.9f, 0f, Fit.Atop, 0f, 1),
                P("prop_byard_ladder01", 0f, 1.8f, 180f), P("prop_mil_crate_01", 1.8f, 2.6f, 10f));
            plan.Glows = new[] { lookout ? (0f, -0.5f, 6.2f, Glow.Beam) : (0f, 0.5f, 6f, Glow.Flood) };
            return plan;
        }

        private static Blueprint Stretch(bool manned)
        {
            var plan = Kit.Make("parapeto", P("prop_mb_hesco_06", -3f, 0f), P("prop_mb_hesco_06", 3f, 0f),
                P("prop_barier_conc_02a", 0f, -0.2f), P("prop_mil_crate_02", -2f, 2.2f, 15f),
                P("prop_pallet_pile_01", 2.4f, 2.4f), P("prop_worklight_03b", 0f, 2.6f, 180f));
            plan.Glows = new[] { (0f, 2.6f, 3f, Glow.Flood) };
            if (manned)
                plan.Posts = new[] { Worker(0f, 1.6f, 180f, "s_m_y_marine_01", "WORLD_HUMAN_BINOCULARS").Sleeping(-2f, 3.2f) };
            return plan;
        }

        private static Blueprint Lamp()
        {
            var plan = Kit.Make("farola", P("prop_worklight_04b", 0f, 0f));
            plan.Glows = new[] { (0f, 0f, 4.5f, Glow.Flood) };
            return plan;
        }

        private static Blueprint Booth() => Kit.Make("garita", P("prop_air_sechut_01", 0f, 0f),
            P("prop_flag_us", 2.2f, 1.2f), P("prop_flag_ls", -2.2f, 1.2f), P("prop_barier_conc_02a", 0f, 3.2f, 90f),
            P("prop_mp_cone_02", 1.6f, 4.2f), P("prop_mp_cone_02", -1.6f, 4.2f));

        private static Blueprint Tall()
        {
            var plan = Kit.Make("barracón", P("prop_container_01a", 0f, 0f, 0f, Fit.Long),
                P("prop_container_01b", 0f, 0f, 0f, Fit.Atop | Fit.Long | Fit.Lookout), P(Sand, -1.5f, 0.9f, 0f, Fit.Atop, 0f, 1),
                P("prop_aerial_01a", 1.5f, -0.6f, 0f, Fit.Atop, 0f, 1), P("prop_byard_ladder01", -1.5f, 1.8f, 180f),
                P("prop_generator_01a", 2.2f, 2.6f), P("prop_skid_chair_01", -2.5f, 2.7f, 160f));
            plan.Glows = new[] { (0f, 1.8f, 2.9f, Glow.Flood) };
            plan.Posts = new[] { Worker(0.6f, 2.2f, 0f, "s_m_y_armymech_01", "WORLD_HUMAN_CLIPBOARD").Sleeping(-1f, 3.4f) };
            return plan;
        }

        private static Blueprint Debris() => Kit.Make("suministros", P("prop_pallet_pile_01", 0f, 0f),
            P("prop_mil_crate_02", 2f, 0.4f, 10f), P("prop_boxpile_07d", -2f, 0.3f),
            P("prop_jerrycan_01a", 0.6f, 1.8f), P("prop_barrel_01a", -1f, -1.8f), P("prop_generator_03a", 3.6f, -1f, 30f));
    }
}
