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

        /// <summary>Algunas viviendas, almacenes y otros están abandonados (10 % según la partida y la clave): perfil pobre.</summary>
        public InteriorLootRule Adjust(string type, string key, InteriorLootRule rule)
        {
            if (type == null || Array.IndexOf(InteriorLootSettings.AbandonedTypes, type) < 0) return rule;
            return Math.Abs((long)Mix(key, -1)) % 100 < InteriorLootSettings.AbandonedShare * 100f ? InteriorLootSettings.Abandoned : rule;
        }

        public List<PlannedItem> Build(string key, int cycle, InteriorLootRule rule, IList<int> rooms, Func<int, string> roomName)
        {
            int mix = Mix(key, cycle);
            var random = new Random(mix);
            var roller = new LootRoller(random.NextDouble);
            var plan = new List<PlannedItem>();
            if (random.NextDouble() < rule.Empty) return plan;
            double span = rule.Min + random.NextDouble() * (rule.Max - rule.Min);
            int count = Math.Min(InteriorLootSettings.MaxPerInterior, LootTuning.Rolls((int)Math.Round(span * InteriorLootSettings.Amount * InteriorLootSettings.Difficulty)));
            int rare = 0;
            for (int i = 0; i < count; i++)
            {
                float quality = rule.Place == LootPlace.Abandoned && random.NextDouble() < InteriorLootSettings.AbandonedGoodRoll ? 1f : rule.Quality;
                int room = rooms[i % rooms.Count];
                LootPlace place = RoomPlaces.For(rule.Place, roomName(room));
                if (place == LootPlace.Armory || place == LootPlace.MilArmory) quality = Math.Min(1f, quality + 0.15f);
                var stack = roller.Roll(place, quality);
                bool furniture = random.NextDouble() < InteriorLootSettings.FurnitureShare;
                if (stack == null || RareLedger.IsRare(stack) && rare++ >= BalanceSettings.RarePerInterior) continue;
                plan.Add(new PlannedItem { Index = i, Stack = stack, Furniture = furniture, Room = room, Seed = unchecked(mix + i * 7919) });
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
