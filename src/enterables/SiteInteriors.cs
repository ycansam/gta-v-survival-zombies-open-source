using System.Collections.Generic;

namespace UltimoRefugio.Enterables
{
    /// <summary>Un punto dentro de un interior: su MLO, la fila I de mlo.txt que lo sitúa, dónde se aterriza y sus IPL.</summary>
    internal sealed class InteriorPoint
    {
        public string Mlo, Ymap;
        public float X, Y, Z;
        public string[] Ipls;
    }

    /// <summary>Interior al que lleva cada sitio (datos puros). Los que no salen aquí usan el suyo propio o se entran andando.</summary>
    internal static class SiteInteriors
    {
        // Mapa base: sin IPL.
        public static readonly InteriorPoint Sheriff = Base("v_sheriff", "lr_cs4_10_interior_v_sheriff_milo_", 1854.25f, 3686.74f, 34.27f);
        public static readonly InteriorPoint Sheriff2 = Base("v_sheriff2", "hei_cs1_16_interior_v_sheriff2_milo_", -445.25f, 6013.16f, 31.72f);
        public static readonly InteriorPoint PoliceHub = Base("v_policehub", "dt1_19_interior_v_policehub_milo_", 441f, -982f, 30.7f);
        public static readonly InteriorPoint Hospital = Base("v_hospint_4f", "v_hospint_4f_milo", 307.17f, -590.81f, 43.28f);
        public static readonly InteriorPoint Apartment = Base("v_studio_lo", "hei_hw1_blimp_interior_v_studio_lo_milo_", 261.46f, -998.82f, -99.01f);
        public static readonly InteriorPoint Garage = Base("v_garagem", "hei_hw1_blimp_interior_v_garagem_milo_", 197.82f, -1002.29f, -99.66f);
        public static readonly InteriorPoint Franklin = Base("v_franklins", "lr_sc1_11_interior_v_franklins_milo_", -14.5f, -1438.3f, 31.1f);

        // De los DLC: el IPL es el propio ymap.
        private static readonly InteriorPoint Bounty = Dlc("m24_1_dlc_int_bounty", "m24_1_int_placement_m24_1_interior_dlc_int_bounty_milo_", 565.89f, -2688.76f, -50f);
        private static readonly InteriorPoint Tuner = Dlc("tr_tuner_mod_garage", "tr_int_placement_tr_interior_0_tuner_mod_garage_milo_", -1350f, 160f, -100f);
        private static readonly InteriorPoint Xm3 = Dlc("xm3_dlc_int_03_xm3", "xm3_int_placement_xm3_interior_2_dlc_int_03_xm3_milo_", 570f, -415f, -70f);
        private static readonly InteriorPoint Trailer = new InteriorPoint
        {
            Mlo = "v_trailer", Ymap = "trevorstrailer", X = 1975.55f, Y = 3820.54f, Z = 33.45f, Ipls = new[] { "TrevorsMP" },
        };

        private static readonly Dictionary<string, InteriorPoint> Sites = new Dictionary<string, InteriorPoint>
        {
            ["poli_sandy"] = Sheriff,
            ["poli_paleto"] = Sheriff2,
            ["poli_vespucci"] = PoliceHub,
            ["poli_davis"] = PoliceHub,
            ["hosp_sandy"] = Hospital,
            ["hosp_paleto"] = Hospital,
            ["hosp_zonah"] = Hospital,
            ["hosp_central"] = Hospital,
            ["casa_franklin1"] = Franklin,
            ["casa_michael"] = Base("v_michael", "hei_bh1_48_interior_v_michael_milo_", -807.34f, 174.98f, 72.2f),
            ["casa_franklin2"] = Base("v_franklinshouse", "apa_ch2_05c_interior_v_franklinshouse_milo_", 3.2f, 529.78f, 170.6f),
            ["apto_floyd"] = Base("v_trevors", "hei_vb_30_interior_v_trevors_milo_", -1150.7f, -1520.7f, 10.6f),
            ["taller_burton"] = Base("v_carmod", "apa_bt1_02_interior_v_carmod_milo_", -342.73f, -131.94f, 39f),
            ["taller_harmony"] = Base("v_carmod3", "lr_cs6_03_interior_v_carmod3_milo_", 1174.97f, 2641.4f, 37.8f),
            ["taller_aeropuerto"] = Base("v_carmod", "hei_ap1_04_interior_v_carmod_milo_", -1148.98f, -2004.45f, 13.2f),
            ["taller_lamesa"] = Base("v_lockup", "hei_id2_11_interior_v_lockup_milo_", 732.03f, -1070.52f, 22.2f),
            ["m24_1_bailoffice_davis"] = Bounty,
            ["m24_1_bailoffice_delperro"] = Bounty,
            ["m24_1_bailoffice_missionrow"] = Bounty,
            ["m24_1_bailoffice_paletobay"] = Bounty,
            ["m24_1_bailoffice_vinewood"] = Bounty,
            ["tr_tuner_shop_burton"] = Tuner,
            ["tr_tuner_shop_mesa"] = Tuner,
            ["tr_tuner_shop_mission"] = Tuner,
            ["tr_tuner_shop_rancho"] = Tuner,
            ["tr_tuner_shop_strawberry"] = Tuner,
            ["xm3_warehouse"] = Xm3,
            ["xm3_warehouse_grnd"] = Xm3,
            ["m23_1_garage"] = Garage,
            ["m23_2_vinewood_garage"] = Garage,
            ["m25_1_garage"] = Garage,
            ["methtrailer_grp1"] = Trailer,
        };

        public static InteriorPoint For(string siteId) => siteId != null && Sites.TryGetValue(siteId, out var point) ? point : null;

        private static InteriorPoint Base(string mlo, string ymap, float x, float y, float z) =>
            new InteriorPoint { Mlo = mlo, Ymap = ymap, X = x, Y = y, Z = z, Ipls = new string[0] };

        private static InteriorPoint Dlc(string mlo, string ymap, float x, float y, float z) =>
            new InteriorPoint { Mlo = mlo, Ymap = ymap, X = x, Y = y, Z = z, Ipls = new[] { ymap } };
    }
}
