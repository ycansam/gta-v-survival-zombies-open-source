using System.Collections.Generic;

namespace UltimoRefugio.Decor
{
    /// <summary>En qué biomas encaja cada modelo, por fragmentos de su nombre (gana la primera regla). Sin regla: en todos.</summary>
    internal static class BiomeTags
    {
        private const Biome Green = Biome.Forest | Biome.Mountain | Biome.Coast | Biome.Farm | Biome.Residential | Biome.Urban;
        private const Biome Dry = Biome.Desert | Biome.Mountain | Biome.Urban | Biome.Farm;

        private static readonly (string[] Keys, Biome Mask)[] Rules =
        {
            (new[] { "cactus", "joshua", "agave", "aloevera", "brittlebush", "scrub_bush", "mquite" }, Biome.Desert),
            (new[] { "s_pine_dead" }, Biome.Mountain | Biome.Forest | Biome.Desert),
            (new[] { "dryweed", "weeddry", "weeddead", "grass_dry", "bush_dead" }, Dry),
            (new[] { "pine", "cedar", "cypress" }, Biome.Forest | Biome.Mountain),
            (new[] { "birch", "maple", "tree_oak", "eng_oak", "fallen", "tree_log", "stump" }, Biome.Forest),
            (new[] { "fern" }, Biome.Forest | Biome.Mountain | Biome.Coast),
            (new[] { "plant_group" }, Biome.Forest | Biome.Mountain | Biome.Farm | Biome.Coast),
            (new[] { "palm" }, Biome.Coast | Biome.Residential | Biome.Urban),
            (new[] { "mang", "mgrv", "seagrape", "reeds", "cane", "paradise" }, Biome.Coast),
            (new[] { "eucalip" }, Biome.Coast | Biome.Farm | Biome.Residential),
            (new[] { "olive" }, Biome.Farm | Biome.Coast | Biome.Desert),
            (new[] { "crop", "corn", "haybale", "bush_grape" }, Biome.Farm),
            (new[] { "lficus", "jacada" }, Biome.Residential | Biome.Urban | Biome.Coast),
            (new[] { "pot_plant", "bush_neat", "bush_ornament", "boxwood", "rosemary", "buddleia", "bgnvla", "monstera", "plant_flower", "flowerweed", "clover" }, Biome.Residential),
            (new[] { "veg_grass", "weeds_nxg", "grass_001", "grass_ca", "grass_da", "bush_lrg", "bush_med", "skunk", "bushyba", "leafybush" }, Green),
            (new[] { "prop_tree_", "prop_prop_tree" }, Green),
        };

        private static readonly Dictionary<string, Biome> Cache = new Dictionary<string, Biome>();

        public static Biome For(string model)
        {
            if (Cache.TryGetValue(model, out var cached)) return cached;
            var mask = Biome.Any;
            foreach (var rule in Rules)
            {
                bool hit = false;
                foreach (var key in rule.Keys) if (model.Contains(key)) { hit = true; break; }
                if (!hit) continue;
                mask = rule.Mask;
                break;
            }
            Cache[model] = mask;
            return mask;
        }
    }
}
