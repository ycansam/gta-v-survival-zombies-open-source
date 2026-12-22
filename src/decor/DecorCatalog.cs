using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Decor
{
    /// <summary>Modelos candidatos por tipo. Ninguno está verificado: ModelProbe decide cuáles existen.</summary>
    internal static class DecorCatalog
    {
        public static readonly Dictionary<DecorKind, string[]> Candidates = new Dictionary<DecorKind, string[]>
        {
            // Nombres comprobados contra PropList.txt de Menyoo; ModelProbe descarta además los que midan mal. El bioma de cada uno: BiomeTags.
            [DecorKind.Grass] = Join(L("prop_veg_grass_01_", "a", "b", "c", "d"), L("prop_veg_grass_02_", "a"), N("prop_grass_dry_", 2, 3),
                L("prop_", "grass_001_a", "grass_ca", "grass_da", "dryweed_001_a", "dryweed_002_a", "weed_001_aa", "weed_002_ba"),
                N("prop_weeds_nxg", 1, 9), L("prop_weeds_nxg", "01b", "02b", "03b", "04b", "05b", "06b", "08b"), N("prop_weeddry_nxg", 1, 5), L("prop_weeddry_nxg", "01b", "02b", "03b"),
                N("prop_weeddead_nxg", 1, 2), L("prop_", "plant_clover_01", "plant_clover_02", "flowerweed_005_a"),
                L("proc_sml_reeds_01", "", "b", "c")),
            [DecorKind.Weed] = Join(N("prop_weed_", 1, 2), L("prop_", "fernba", "fernbb"), L("prop_plant_fern_", "01a", "01b", "02a", "02b", "02c"),
                L("prop_plant_group_", "01", "02", "03", "04", "05", "06a", "06b", "06c"), N("prop_plant_flower_", 1, 4), L("prop_plant_paradise", "", "_b"),
                L("prop_veg_crop_", "01", "02", "03_cab", "03_pump", "04", "04_leaf", "05", "06", "tr_01", "tr_02")),
            [DecorKind.Bush] = Join(L("prop_bush_lrg_", "01", "01b", "01c", "01c_cr", "01d", "01e", "01e_cr", "01e_cr2", "02", "02b", "03", "04b", "04c", "04d"),
                L("prop_bush_med_", "01", "02", "03", "03_cr", "03_cr2", "05", "06", "07"), N("prop_bush_neat_", 1, 8), N("prop_bush_ornament_", 1, 4),
                L("prop_", "bush_dead_02", "bush_grape_01", "agave_01", "agave_02", "aloevera_01", "skunk_bush_01", "small_bushyba", "veg_corn_01", "plant_01a", "plant_01b"),
                L("prop_cactus_", "01a", "01b", "01c", "01d", "01e", "02", "03"), L("prop_plant_cane_", "01a", "01b", "02a", "02b"), L("prop_plant_palm_", "01a", "01b", "01c"),
                L("proc_", "brittlebush_01", "leafybush_01", "scrub_bush01"),
                L("prop_bush_ivy_", "01_2m", "01_top", "02_1m", "02_top"), L("h4_prop_bush_", "fern_low_01", "fern_tall_cc", "mang_low_aa", "mang_low_ab", "seagrape_low_01", "buddleia_low_01", "boxwood_med_01", "rosemary_lrg_01", "bgnvla_sml_01", "bgnvla_med_01", "monstera_med_01")),
            [DecorKind.Tree] = Join(N("prop_tree_birch_", 1, 5), L("prop_tree_birch_", "03b"), L("prop_tree_", "cedar_02", "cedar_03", "cedar_04", "cedar_s_01", "cedar_s_02", "cedar_s_04", "cedar_s_05", "cedar_s_06",
                "cypress_01", "pine_01", "pine_02", "jacada_01", "jacada_02", "lficus_02", "lficus_03", "lficus_05", "lficus_06", "maple_02", "maple_03", "olive_01", "olive_cr2", "oak_01",
                "eng_oak_01", "eng_oak_cr2", "eucalip_01", "mquite_01", "fallen_01", "fallen_02", "fallen_pine_01", "stump_01", "log_01", "log_02"),
                L("prop_", "s_pine_dead_01", "prop_tree_01", "prop_tree_02", "fan_palm_01a"), L("prop_joshua_tree_", "01a", "01b", "01c", "01d", "01e", "02a", "02b", "02c", "02d", "02e"),
                L("prop_cactus_", "01a", "01b", "01c", "01d", "01e"), L("prop_palm_fan_", "02_a", "02_b", "03_a", "03_b", "03_c", "03_d", "04_a", "04_b", "04_c", "04_d"),
                L("prop_palm_huge_01", "a", "b"), L("prop_palm_med_01", "a", "b", "c", "d"), L("prop_palm_sm_01", "a", "d", "e", "f"),
                L("h4_prop_tree_", "palm_fan_bea_03b", "blk_mgrv_med_01", "blk_mgrv_lrg_01")),
            [DecorKind.Vine] = N("prop_ivy_", 1, 2),
            [DecorKind.Pile] = Join(L("prop_haybale_", "01", "02", "03"), L("prop_haybale_stack_", "01"), N("prop_rub_pile_", 1, 4), N("prop_rub_boxpile_", 1, 9), N("prop_rub_cardpile_", 1, 7), N("prop_rub_planks_", 1, 4),
                N("prop_rub_scrap_", 2, 7), N("prop_rub_couch", 1, 4), N("prop_rub_matress_", 1, 4), L("prop_rub_cage01", "a", "b", "c", "d", "e"),
                N("prop_rub_tyre_", 1, 3), N("prop_rub_tyre_dam", 1, 3, 1), L("prop_rub_", "washer_01", "wheel_01", "trolley01a", "trolley02a"),
                L("prop_", "cs_trolley_01", "pallet_pile_01", "pallet_02a"), N("prop_tyre_wall_", 1, 5),
                L("prop_bench_", "01a", "02", "05", "07", "09"), L("prop_chair_", "01a", "01b"), L("prop_table_", "01", "04_chr", "06", "06_chr", "07", "01_chr_b")),
            [DecorKind.Litter] = Join(N("prop_rub_litter_", 1, 9), L("prop_cs_rub_box_", "01", "02")),
            [DecorKind.Bag] = Join(N("prop_rub_binbag_", 1, 8), L("prop_cs_rub_binbag_", "01")),
            [DecorKind.Bin] = Join(L("prop_bin_", "01a", "02a", "03a", "04a", "05a", "06a", "07a", "08a", "09a"),
                L("prop_dumpster_", "01a", "02a", "02b", "4b"), N("prop_skip_", 1, 8, 2, "a"), L("prop_bin_", "12a"),
                L("prop_", "news_disp_02a", "fire_hydrant_1", "fire_hydrant_2", "parknmeter_01", "parknmeter_02", "phonebox_01a", "phonebox_01b", "phonebox_04",
                    "roadcone01a", "bollard_01c", "bollard_04", "bollard_02a", "sprink_park_01")),
            [DecorKind.Fence] = Join(N("prop_barrier_work", 1, 6, 2, "a"), L("prop_", "fnclink_03e", "fncwood_14a", "fnclink_02a", "fnclink_02c", "fnclink_05a", "fncres_01a", "fncglass_01a",
                    "fnc_omesh_01a", "fnc_omesh_02a", "fnc_omesh_03a", "sec_barrier_ld_01a", "barriercrash_02", "barrier_work06b", "barrier_work01b", "barrier_wat_01a"),
                L("prop_sign_road_", "03e", "03g", "03m", "05a", "05f"), L("prop_", "sign_parking_1", "consign_01a", "traffic_01a", "traffic_01b", "traffic_01d", "traffic_03a")),
            [DecorKind.Wreck] = Join(N("prop_rub_carwreck_", 2, 17, 1), L("prop_rub_", "buswreck_01")),
            [DecorKind.Block] = Join(L("prop_conc_blocks01", "a", "b", "c"), L("prop_", "conc_sacks_02a", "rock_4_big", "pipes_conc_01", "barier_conc_02a"),
                L("prop_rock_1_", "a", "b", "c", "d", "e", "f", "g", "h", "i")),
        };

        public static IEnumerable<KeyValuePair<DecorKind, string>> All =>
            Candidates.SelectMany(p => p.Value.Select(n => new KeyValuePair<DecorKind, string>(p.Key, n)));

        /// <summary>Identifica la lista de candidatos: si cambia, modelos.txt está obsoleto y se vuelve a verificar.</summary>
        public static readonly string Version = Hash();

        private static string Hash()
        {
            uint h = 2166136261;
            foreach (var p in Candidates.OrderBy(c => (int)c.Key))
                foreach (var ch in p.Key + ":" + string.Join(",", p.Value)) h = (h ^ ch) * 16777619;
            return h.ToString("x8");
        }

        private static string[] N(string prefix, int from, int to, int digits = 2, string suffix = "") =>
            Enumerable.Range(from, to - from + 1).Select(i => prefix + i.ToString("D" + digits) + suffix).ToArray();

        private static string[] L(string prefix, params string[] endings) => endings.Select(e => prefix + e).ToArray();

        private static string[] Join(params string[][] lists) => lists.SelectMany(l => l).ToArray();
    }
}
