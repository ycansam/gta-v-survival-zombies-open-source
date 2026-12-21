using static UltimoRefugio.Items.ItemCategory;

namespace UltimoRefugio.Items
{
    /// <summary>Qué objeto del juego representa en el suelo a cada tipo de objeto (el primero que exista).</summary>
    internal static class ItemModels
    {
        public const string Fallback = "prop_cs_cardbox_01";

        public static string[] For(ItemDef def)
        {
            switch (def.Category)
            {
                case Food: return new[] { "prop_cs_burger_01", "prop_cs_shopping_bag", Fallback };
                case Drink: return new[] { "prop_ld_flow_bottle", "prop_cs_bottle_01", Fallback };
                case Medicine: return new[] { "prop_ld_health_pack", Fallback };
                case Fuel: return new[] { "prop_jerrycan_01a", "w_am_jerrycan", Fallback };
                case Tool: return new[] { "prop_tool_box_04", "prop_toolchest_05", Fallback };
                case Building: return new[] { "prop_cons_plank", "prop_woodpile_01a", Fallback };
                case Scrap: return new[] { "prop_rub_carpart_02", "prop_rub_scrap_02", Fallback };
                case Mechanical: return new[] { "prop_rub_carpart_03", "prop_car_engine_01", Fallback };
                case Electronic: return new[] { "prop_cs_tablet", "prop_pc_01a", Fallback };
                case Ammo: return new[] { "prop_box_ammo03a", "prop_box_ammo04a", Fallback };
                case Attachment: return new[] { "prop_box_guncase_01a", "prop_box_ammo03a", Fallback };
                case Weapon: return new[] { "prop_box_guncase_01a", Fallback };
                case Clothing: return new[] { "prop_cs_shopping_bag", "prop_ld_suitcase_01", Fallback };
                case Backpack: return new[] { "prop_michael_backpack", "p_ld_heist_bag_01", "prop_cs_shopping_bag", Fallback };
                case Special: return new[] { "prop_ld_case_01", "prop_ld_suitcase_01", Fallback };
                default: return new[] { "prop_cs_shopping_bag", Fallback };
            }
        }
    }
}
