using UltimoRefugio.Items;

namespace UltimoRefugio.Containers
{
    /// <summary>Conjuntos completos según el lugar (datos puros).</summary>
    internal static class ClothingSets
    {
        public const double Chance = 0.05;

        public static string[] Of(LootPlace place)
        {
            switch (place)
            {
                case LootPlace.Police:
                case LootPlace.Armory: return new[] { "cloth_police", "cloth_armor", "cloth_boots" };
                case LootPlace.Military:
                case LootPlace.MilBarracks:
                case LootPlace.MilArmory:
                case LootPlace.MilDepot: return new[] { "cloth_military", "cloth_vest", "cloth_boots" };
                case LootPlace.Hospital: return new[] { "cloth_shirt", "cloth_pants", "cloth_shoes", "cloth_mask" };
                case LootPlace.Workshop:
                case LootPlace.Factory:
                case LootPlace.Construction:
                case LootPlace.FireStation: return new[] { "cloth_work", "cloth_helmet", "cloth_boots" };
                default: return new string[0];
            }
        }
    }
}
