using System.Collections.Generic;

namespace UltimoRefugio.Items
{
    /// <summary>
    /// Cuánto se favorece cada rareza según el tipo de lugar (datos puros). Se multiplica por el peso base de la rareza:
    /// el orden es común, poco común, raro, épico, dorado. Los lugares sin entrada usan 1 en todo.
    /// </summary>
    internal static class RarityProfile
    {
        private static readonly Dictionary<LootPlace, float[]> Factors = new Dictionary<LootPlace, float[]>
        {
            [LootPlace.Hospital] = new[] { 0.8f, 1.4f, 1.8f, 1.5f, 0.8f },
            [LootPlace.Police] = new[] { 0.5f, 1.0f, 2.0f, 2.5f, 2.0f },
            [LootPlace.Military] = new[] { 0.3f, 0.8f, 2.0f, 3.5f, 3.0f },
            [LootPlace.Shop] = new[] { 1.0f, 1.2f, 1.0f, 0.8f, 0.5f },
            [LootPlace.Supermarket] = new[] { 1.5f, 1.2f, 0.5f, 0.2f, 0.1f },
            [LootPlace.Station] = new[] { 1.3f, 1.2f, 0.8f, 0.4f, 0.2f },
            [LootPlace.Workshop] = new[] { 1.0f, 1.3f, 1.3f, 0.7f, 0.3f },
            [LootPlace.Garage] = new[] { 1.0f, 1.3f, 1.2f, 0.7f, 0.3f },
            [LootPlace.Warehouse] = new[] { 1.1f, 1.2f, 1.2f, 1.0f, 0.6f },
            [LootPlace.Home] = new[] { 1.4f, 1.2f, 0.7f, 0.4f, 0.2f },
            [LootPlace.Office] = new[] { 1.0f, 1.2f, 1.2f, 1.2f, 0.8f },
            [LootPlace.FireStation] = new[] { 1.0f, 1.3f, 1.3f, 0.8f, 0.4f },
            [LootPlace.Bar] = new[] { 1.4f, 1.2f, 0.7f, 0.3f, 0.1f },
            [LootPlace.Motel] = new[] { 1.4f, 1.2f, 0.7f, 0.4f, 0.2f },
            [LootPlace.Government] = new[] { 0.8f, 1.1f, 1.4f, 1.4f, 1.0f },
            [LootPlace.Abandoned] = new[] { 2.0f, 1.0f, 0.4f, 0.1f, 0.05f },
            [LootPlace.Other] = new[] { 1.2f, 1.0f, 0.9f, 0.7f, 0.5f },
        };

        public static float Factor(LootPlace place, Rarity rarity) =>
            Factors.TryGetValue(place, out var f) ? f[(int)rarity] : 1f;
    }
}
