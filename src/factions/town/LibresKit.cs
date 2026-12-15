using static UltimoRefugio.Rivals.Settlement.Blueprint;
using static UltimoRefugio.Rivals.Settlement.Kit;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>Los Libres: chatarra, bidones ardiendo y bombillas.</summary>
    internal static class LibresKit
    {
        private const string Stove = "prop_hobo_stove_01";

        public static Kit Make()
        {
            int shelters = 0, tents = 0;
            return new Kit
            {
                Boxes = new[] { "prop_container_02a", "prop_container_03a", "prop_container_04a" },
                Gate = Gate, Stretch = Stretch, Bastion = Bastion, Lamp = Lamp, Booth = Booth, Tall = Tall,
                Shack = Kit.Chabola, Debris = Debris, Barrel = Barrel,
                Garland = () => Guirnalda("prop_dock_woodpole1"),
                Shelter = () => Shelter(shelters++ % 2 == 0 ? "prop_homeles_shelter_01" : "prop_homeles_shelter_02"),
                Tent = () => QuarterBlueprints.Tienda(tents++ % 2 == 0 ? "prop_skid_tent_03" : "prop_skid_tent_01b"),
            };
        }

        private static Blueprint Gate()
        {
            var plan = Kit.Make("boca del autobús", P("prop_rub_carwreck_2", 0f, -5.5f, 90f, Fit.Flip),
                P("prop_rub_carwreck_5", 0f, 5.5f, 90f, Fit.Side), P(Stove, -2.5f, -3.2f), P(Stove, -2.5f, 3.2f),
                P("prop_cs_protest_sign_02", 2.5f, -3f, -90f), P("prop_cs_protest_sign_04a", 2.5f, 3f, -90f),
                P("prop_worklight_03b", 2f, -2.2f, -90f));
            plan.Glows = new[] { (-2.5f, -3.2f, 1.1f, Glow.Fire), (-2.5f, 3.2f, 1.1f, Glow.Fire), (2f, -2.2f, 3f, Glow.Flood) };
            plan.Posts = new[] { Guard(-1f, -2.2f, "g_m_y_lost_02"), Guard(-1f, 2.2f, "g_m_y_lost_02") };
            return plan;
        }

        private static Blueprint Bastion(bool lookout)
        {
            var plan = Kit.Make("bastión", P("prop_container_02a", 0f, 0f, 0f, Fit.Long),
                P("prop_container_03a", 0f, 0f, 90f, Fit.Atop | Fit.Lookout),
                P("prop_rub_tyre_01", 1.2f, 1f, 0f, Fit.Atop, 0f, 1), P("prop_byard_scfhold01", 0f, 2.6f),
                P("prop_barrel_02a", -1.6f, 2.4f));
            plan.Glows = new[] { lookout ? (0f, 0f, 6.2f, Glow.Beam) : (0f, 1.5f, 5.5f, Glow.Flood) };
            return plan;
        }

        private static Blueprint Stretch(bool manned)
        {
            var plan = Kit.Make("chatarrería", P("prop_tyre_wall_05", -3f, 0f), P("prop_pallet_pile_02", 0f, 0f),
                P("prop_rub_carwreck_8", 3.5f, 0.2f, 90f, Fit.Flip), P(Stove, 0f, 2.4f),
                P("prop_cs_protest_sign_01", -2.5f, 2.2f), P("prop_rub_tyre_dam1", 2f, 2.6f, 30f));
            plan.Glows = new[] { (0f, 2.4f, 1.1f, Glow.Fire) };
            if (manned)
                plan.Posts = new[] { Worker(-1.5f, 1.4f, 180f, "a_m_m_salton_02", "WORLD_HUMAN_WELDING").Sleeping(-3f, 3.2f) };
            return plan;
        }

        private static Blueprint Lamp()
        {
            var plan = Kit.Make("poste", P("prop_dock_woodpole1", 0f, 0f),
                P("prop_barebulb_01", 0.3f, 0f, 0f, Fit.Hang, 0.4f, 0));
            plan.Glows = new[] { (0f, 0f, 3.6f, Glow.Bulb) };
            return plan;
        }

        private static Blueprint Booth() => Kit.Make("taquilla", P("prop_pier_kiosk_01", 0f, 0f),
            P("prop_beggers_sign_03", 1.8f, 1.2f), P("prop_rub_couch03", -2.2f, 1.6f, 20f));

        private static Blueprint Tall()
        {
            var plan = Kit.Make("torre de chapa", P("prop_container_02a", 0f, 0f, 0f, Fit.Long),
                P("prop_container_03a", 0f, 0f, 90f, Fit.Atop | Fit.Lookout), P("prop_rub_tyre_01", 1f, 0.4f, 0f, Fit.Atop, 0f, 1),
                P("prop_byard_ladder01", -1.4f, 1.8f, 180f), P("prop_rub_couch01", 1.8f, 2.6f, 180f), P(Stove, -2.4f, 2.8f));
            plan.Glows = new[] { (0f, 1.8f, 2.8f, Glow.Bulb), (-2.4f, 2.8f, 1.1f, Glow.Fire) };
            plan.Posts = new[] { Worker(0.4f, 2f, 0f, "a_m_y_methhead_01", "WORLD_HUMAN_DRINKING").Sleeping(-1f, 3.6f) };
            return plan;
        }

        private static Blueprint Shelter(string model)
        {
            var plan = Kit.Make("refugio de cartones", P(model, 0f, 0f), P("prop_rub_couch02", 2.6f, 1.2f, -30f));
            plan.Beds = new[] { (0f, 0f, 0f) };
            return plan;
        }

        private static Blueprint Debris() => Kit.Make("escombros", P("prop_rub_pile_03", 0f, 0f),
            P("prop_rub_carpart_03", 2f, 1f, 40f), P("prop_rub_tyre_dam1", -1.6f, 0.8f));

        private static Blueprint Barrel()
        {
            var plan = Kit.Make("bidón con fuego", P(Stove, 0f, 0f), P("prop_skid_chair_02", 1.3f, 0.4f, -110f));
            plan.Glows = new[] { (0f, 0f, 1.1f, Glow.Fire) };
            return plan;
        }
    }
}
