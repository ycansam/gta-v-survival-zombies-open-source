using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Config;
using UltimoRefugio.Items;

namespace UltimoRefugio.Interiors.Loot
{
    /// <summary>Un objeto del plan: su índice (para marcarlo como cogido), qué es, a qué habitación toca y si va sobre un mueble.</summary>
    internal sealed class PlannedItem
    {
        public int Index, Room, Seed, Attempts;
        public ItemStack Stack;
        public bool Furniture;
    }

    /// <summary>Sorteo determinista del botín de un interior: misma partida, mismo interior y mismo ciclo dan siempre lo mismo.</summary>
    internal sealed class InteriorLootPlan
    {
        private readonly Func<int> _seed;

        public InteriorLootPlan(Func<int> seed) => _seed = seed;

        public List<PlannedItem> Build(string key, int cycle, InteriorLootRule rule, IList<int> rooms)
        {
            int mix = Mix(key, cycle);
            var random = new Random(mix);
            var roller = new LootRoller(random.NextDouble);
            var plan = new List<PlannedItem>();
            if (random.NextDouble() < rule.Empty) return plan;
            double span = rule.Min + random.NextDouble() * (rule.Max - rule.Min);
            int count = Math.Min(InteriorLootSettings.MaxPerInterior, (int)Math.Round(span * InteriorLootSettings.Amount * InteriorLootSettings.Difficulty));
            for (int i = 0; i < count; i++)
            {
                var stack = roller.Roll(rule.Place, rule.Quality) ?? roller.Roll(LootPlace.Other, rule.Quality);
                bool furniture = random.NextDouble() < InteriorLootSettings.FurnitureShare;
                if (stack == null) continue;
                plan.Add(new PlannedItem { Index = i, Stack = stack, Furniture = furniture, Room = rooms[i % rooms.Count], Seed = unchecked(mix + i * 7919) });
            }
            return plan;
        }

        private int Mix(string key, int cycle)
        {
            uint h = 2166136261;
            foreach (char c in key) h = unchecked((h ^ c) * 16777619);
            return unchecked(_seed() ^ (int)h ^ cycle * 40503);
        }
    }
}
