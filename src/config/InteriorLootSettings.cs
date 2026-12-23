using System.Collections.Generic;
using UltimoRefugio.Items;

namespace UltimoRefugio.Config
{
    /// <summary>Qué da un tipo de interior reconocido (tipos de mlo.txt): lugar de botín, cantidad, calidad y reaparición.</summary>
    internal sealed class InteriorLootRule
    {
        public LootPlace Place;
        public int Min, Max;
        public float Quality, Empty;
        public int RegenMs = InteriorLootSettings.RegenMs;
        /// <summary>Reservado: infectados del tipo (hoy los siguen poniendo los sitios entrables).</summary>
        public int Infected;
    }

    /// <summary>Ajustes del botín de interiores (interruptor `botin_interiores`).</summary>
    internal static class InteriorLootSettings
    {
        public const string Switch = "botin_interiores";

        // 1.35: compensa la comida que desplazan las armas.
        public const float Amount = 1.35f, Difficulty = 1f, MinSeparation = 0.8f, FurnitureShare = 0.6f;
        public const int MaxPerInterior = 24, RegenMs = EnterableSettings.RefillMs;
        /// <summary>Espera tras confirmarse el interior, tamaño del paso, candidatos por paso e intentos por objeto.</summary>
        public const int DelayMs = 1500, StepMs = 250, CandidatesPerStep = 6, AttemptsPerItem = 3;

        private static readonly Dictionary<string, InteriorLootRule> Rules = new Dictionary<string, InteriorLootRule>
        {
            ["hospital"] = Rule(LootPlace.Hospital, 5, 10, 0.6f, 0.05f, 2),
            ["comisaria"] = Rule(LootPlace.Police, 5, 9, 0.7f, 0.05f, 2),
            ["bomberos"] = Rule(LootPlace.FireStation, 4, 8, 0.5f, 0.1f, 1),
            ["armeria"] = Rule(LootPlace.Armory, 6, 10, 0.8f, 0.05f, 2),
            ["militar"] = Rule(LootPlace.Military, 6, 10, 0.8f, 0.05f, 3),
            ["gobierno"] = Rule(LootPlace.Government, 4, 8, 0.5f, 0.1f, 1),
            ["supermercado"] = Rule(LootPlace.Supermarket, 6, 12, 0.4f, 0.05f, 2),
            ["motel"] = Rule(LootPlace.Motel, 3, 6, 0.3f, 0.15f, 1),
            ["bar"] = Rule(LootPlace.Bar, 3, 6, 0.3f, 0.1f, 1),
            ["oficina"] = Rule(LootPlace.Office, 3, 6, 0.4f, 0.15f, 1),
            ["taller"] = Rule(LootPlace.Workshop, 4, 8, 0.4f, 0.1f, 1),
            ["garaje"] = Rule(LootPlace.Garage, 3, 7, 0.4f, 0.1f, 1),
            ["almacen"] = Rule(LootPlace.Warehouse, 6, 12, 0.5f, 0.05f, 2),
            ["vivienda"] = Rule(LootPlace.Home, 3, 7, 0.3f, 0.15f, 1),
            ["tienda"] = Rule(LootPlace.Shop, 4, 8, 0.4f, 0.1f, 1),
            ["transito"] = Rule(LootPlace.Other, 0, 3, 0.2f, 0.3f, 0),
            ["otro"] = Rule(LootPlace.Other, 3, 6, 0.3f, 0.15f, 1),
        };

        // Interiores con botín propio por nombre de MLO (manda sobre el tipo).
        private static readonly Dictionary<string, InteriorLootRule> Names =
            new Dictionary<string, InteriorLootRule>(System.StringComparer.OrdinalIgnoreCase)
        {
            ["v_clothesmid"] = Rule(LootPlace.ClothingStore, 6, 11, 0.35f, 0.05f, 1),
            ["v_clotheslo"] = Rule(LootPlace.ClothingStore, 6, 11, 0.35f, 0.05f, 1),
            ["v_clotheshi"] = Rule(LootPlace.ClothingStore, 6, 11, 0.75f, 0.05f, 1),
            ["v_sweat"] = Rule(LootPlace.Textile, 4, 8, 0.4f, 0.1f, 1),
            ["v_sweatempty"] = Rule(LootPlace.Textile, 4, 8, 0.4f, 0.1f, 1),
            ["v_laundromat"] = Rule(LootPlace.Textile, 4, 8, 0.4f, 0.1f, 1),
            ["v_gun"] = Rule(LootPlace.Armory, 6, 10, 0.8f, 0.05f, 2),
            ["v_gun2"] = Rule(LootPlace.Armory, 6, 10, 0.8f, 0.05f, 2),
            ["v_bahama"] = Rule(LootPlace.Bar, 3, 6, 0.3f, 0.1f, 1),
            ["v_hicksbar"] = Rule(LootPlace.Bar, 3, 6, 0.3f, 0.1f, 1),
            ["v_strip3"] = Rule(LootPlace.Bar, 3, 6, 0.3f, 0.1f, 1),
            ["v_lab"] = Rule(LootPlace.Hospital, 8, 14, 0.6f, 0.05f, 2),
            ["v_torture"] = Rule(LootPlace.Warehouse, 6, 12, 0.5f, 0.05f, 2),
        };

        /// <summary>Nulo si ese interior no tiene regla propia.</summary>
        public static InteriorLootRule ForName(string name) =>
            name != null && Names.TryGetValue(name, out InteriorLootRule rule) ? rule : null;

        /// <summary>Parte de los interiores de estos tipos que están abandonados (perfil pobre), y la probabilidad de una tirada buena dentro de ellos.</summary>
        public const float AbandonedShare = 0.10f, AbandonedGoodRoll = 0.03f;
        public static readonly string[] AbandonedTypes = { "vivienda", "almacen", "otro" };
        public static readonly InteriorLootRule Abandoned = Rule(LootPlace.Abandoned, 1, 3, 0f, 0.2f, 1);

        public static IEnumerable<string> Types => Rules.Keys;

        /// <summary>Regla del tipo de sitio; nulo si no hay sitio o su tipo no tiene regla propia.</summary>
        public static InteriorLootRule ForPlace(LootPlace? place)
        {
            if (place == null || place == LootPlace.Other) return null;
            foreach (var rule in Rules.Values)
                if (rule.Place == place) return rule;
            return null;
        }

        public static InteriorLootRule For(string type) =>
            type != null && Rules.TryGetValue(type, out InteriorLootRule rule) ? rule : Rules["otro"];

        private static InteriorLootRule Rule(LootPlace place, int min, int max, float quality, float empty, int infected) =>
            new InteriorLootRule { Place = place, Min = min, Max = max, Quality = quality, Empty = empty, Infected = infected };
    }
}
