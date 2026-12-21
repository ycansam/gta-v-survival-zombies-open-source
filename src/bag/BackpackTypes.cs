using System.Collections.Generic;

namespace UltimoRefugio.Bag
{
    /// <summary>Tabla ajustable de mochilas: huecos y kilos extra sobre la base. Datos puros.</summary>
    internal static class BackpackTypes
    {
        public struct Type
        {
            public int Slots;
            public float Weight;
        }

        public static readonly IReadOnlyDictionary<string, Type> All = new Dictionary<string, Type>
        {
            ["bag_small"] = new Type { Slots = 6, Weight = 8f },    // escolar
            ["bag_medium"] = new Type { Slots = 12, Weight = 16f }, // senderismo
            ["bag_large"] = new Type { Slots = 20, Weight = 30f },  // táctica
        };

        public static bool Is(string id) => id != null && All.ContainsKey(id);

        public static string Describe(string id) =>
            All.TryGetValue(id, out var t) ? $"+{t.Slots} huecos · +{t.Weight:0.#} kg de carga" : "";
    }
}
