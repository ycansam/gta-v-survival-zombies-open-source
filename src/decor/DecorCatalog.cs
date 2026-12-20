using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Decor
{
    /// <summary>Modelos candidatos por tipo. Ninguno está verificado: ModelProbe decide cuáles existen.</summary>
    internal static class DecorCatalog
    {
        public static readonly Dictionary<DecorKind, string[]> Candidates = new Dictionary<DecorKind, string[]>
        {
            [DecorKind.Grass] = Join(L("prop_veg_grass_01_", "a", "b", "c", "d"), L("prop_veg_grass_02_", "a"), N("prop_grass_dry_", 2, 3)),
            [DecorKind.Weed] = N("prop_weed_", 1, 2),
            [DecorKind.Bush] = Join(N("prop_bush_lrg_", 1, 4), L("prop_bush_lrg_", "04b", "04c"), N("prop_bush_med_", 1, 7),
                L("prop_", "bush_dead_02", "plant_fern_01a", "plant_fern_02a", "plant_cane_01a", "plant_01a")),
            [DecorKind.Tree] = Join(N("prop_tree_birch_", 1, 4), L("prop_tree_", "cedar_02", "jacada_01", "maple_02", "olive_01", "oak_01", "eucalip_01",
                "fallen_01", "fallen_02", "stump_01", "log_01")),
            [DecorKind.Vine] = N("prop_ivy_", 1, 2),
            [DecorKind.Pile] = Join(N("prop_rub_pile_", 1, 4), N("prop_rub_boxpile_", 1, 9), N("prop_rub_cardpile_", 1, 7), N("prop_rub_planks_", 1, 4),
                N("prop_rub_scrap_", 2, 7), N("prop_rub_couch", 1, 4), N("prop_rub_matress_", 1, 4), L("prop_rub_cage01", "a", "b", "c", "d", "e"),
                N("prop_rub_tyre_", 1, 3), N("prop_rub_tyre_dam", 1, 3, 1), L("prop_rub_", "washer_01", "wheel_01", "trolley01a", "trolley02a"),
                L("prop_", "cs_trolley_01", "pallet_pile_01", "pallet_02a"), N("prop_tyre_wall_", 1, 5)),
            [DecorKind.Litter] = Join(N("prop_rub_litter_", 1, 9), L("prop_cs_rub_box_", "01", "02")),
            [DecorKind.Bag] = Join(N("prop_rub_binbag_", 1, 8), L("prop_cs_rub_binbag_", "01")),
            [DecorKind.Bin] = Join(L("prop_bin_", "01a", "02a", "03a", "04a", "05a", "06a", "07a", "08a", "09a"),
                L("prop_dumpster_", "01a", "02a", "4b"), N("prop_skip_", 1, 8, 2, "a")),
            [DecorKind.Fence] = Join(N("prop_barrier_work", 1, 6, 2, "a"), L("prop_", "fnclink_03e", "fncwood_14a")),
            [DecorKind.Wreck] = Join(N("prop_rub_carwreck_", 2, 17, 1), L("prop_rub_", "buswreck_01")),
            [DecorKind.Block] = Join(L("prop_conc_blocks01", "a", "b", "c"), L("prop_", "conc_sacks_02a", "rock_4_big", "pipes_conc_01"),
                L("prop_rock_1_", "a", "b", "c", "d", "e", "f", "g", "h", "i")),
        };

        public static IEnumerable<KeyValuePair<DecorKind, string>> All =>
            Candidates.SelectMany(p => p.Value.Select(n => new KeyValuePair<DecorKind, string>(p.Key, n)));

        private static string[] N(string prefix, int from, int to, int digits = 2, string suffix = "") =>
            Enumerable.Range(from, to - from + 1).Select(i => prefix + i.ToString("D" + digits) + suffix).ToArray();

        private static string[] L(string prefix, params string[] endings) => endings.Select(e => prefix + e).ToArray();

        private static string[] Join(params string[][] lists) => lists.SelectMany(l => l).ToArray();
    }
}
