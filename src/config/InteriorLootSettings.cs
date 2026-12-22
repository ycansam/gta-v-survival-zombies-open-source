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

        public const float Amount = 1f, Difficulty = 1f, MinSeparation = 0.8f, FurnitureShare = 0.6f;
        public const int MaxPerInterior = 24, RegenMs = EnterableSettings.RefillMs;
        /// <summary>Espera tras confirmarse el interior, tamaño del paso, candidatos por paso e intentos por objeto.</summary>
        public const int DelayMs = 1500, StepMs = 250, CandidatesPerStep = 6, AttemptsPerItem = 3;

        private static readonly Dictionary<string, InteriorLootRule> Rules = new Dictionary<string, InteriorLootRule>
        {
            ["hospital"] = Rule(LootPlace.Hospital, 5, 10, 0.6f, 0.05f, 2),
            ["comisaria"] = Rule(LootPlace.Police, 5, 9, 0.7f, 0.05f, 2),
            ["bomberos"] = Rule(LootPlace.FireStation, 4, 8, 0.5f, 0.1f, 1),
            ["armeria"] = Rule(LootPlace.Police, 6, 10, 0.8f, 0.05f, 2),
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

        /// <summary>Parte de los interiores de estos tipos que están abandonados (perfil pobre), y la probabilidad de una tirada buena dentro de ellos.</summary>
        public const float AbandonedShare = 0.10f, AbandonedGoodRoll = 0.03f;
        public static readonly string[] AbandonedTypes = { "vivienda", "almacen", "otro" };
        public static readonly InteriorLootRule Abandoned = Rule(LootPlace.Abandoned, 1, 3, 0f, 0.2f, 1);

        public static IEnumerable<string> Types => Rules.Keys;

        public static InteriorLootRule For(string type) =>
            type != null && Rules.TryGetValue(type, out InteriorLootRule rule) ? rule : Rules["otro"];

        private static InteriorLootRule Rule(LootPlace place, int min, int max, float quality, float empty, int infected) =>
            new InteriorLootRule { Place = place, Min = min, Max = max, Quality = quality, Empty = empty, Infected = infected };
    }
}
