using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Bag;
using UltimoRefugio.Containers;
using UltimoRefugio.Resources;
using UltimoRefugio.Items;
using UltimoRefugio.Vehicles;

namespace LootSim
{
    /// <summary>Miles de traspasos, guardados y cargas al azar: el total de cada objeto y estado no cambia.</summary>
    internal static class DuplicationChecks
    {
        private static string Census(IEnumerable<ItemStack> stacks) => string.Join("|", stacks
            .GroupBy(s => s.Def.Id + "/" + s.Condition + "/" + s.Charge).OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => g.Key + "=" + g.Sum(s => s.Count)));

        private static IEnumerable<ItemStack> All(SlotInventory inv) =>
            Enumerable.Range(0, inv.Size).Select(i => inv[i]).Where(s => s != null);

        private static ItemStack Some(Random random)
        {
            var roller = new LootRoller(random.NextDouble);
            return roller.Roll(LootPlace.Military, 1f);
        }

        // Coches que se mueven (cambian de clave), guardan y cargan mientras se pasan cosas.
        private static void Vehicles(IList<string> failures)
        {
            var random = new Random(5);
            var book = new StashBook(() => null);
            var keys = Enumerable.Range(0, 20).Select(i => "m" + i + ":T").ToList();
            var all = new List<ItemStack>();
            foreach (var key in keys)
            {
                var box = new SlotInventory(12, 200f);
                for (int i = 0; i < 4; i++) if (Some(random) is ItemStack s) box.TryAdd(s);
                book.Add(key, box);
                book.MarkModified(key);
                all.AddRange(All(box));
            }
            string before = Census(all);
            var pack = new SlotInventory(40, 150f);
            SlotInventory Box(string key) { book.TryGet(key, out var b); return b; }
            for (int step = 0; step < 8000; step++)
            {
                int k = random.Next(keys.Count);
                var box = Box(keys[k]);
                if (box == null) { failures.Add("duplicación: coche perdido " + keys[k]); return; }
                bool take = random.Next(2) == 0;
                var from = take ? box : pack;
                StackTransfer.Move(from, take ? pack : box, random.Next(from.Size), random.Next(2) == 0 ? 1 : int.MaxValue);
                book.MarkModified(keys[k]);
                if (step % 700 == 699)
                {
                    string moved = "u" + step + ":T";
                    book.Move(keys[k], moved);
                    if (book.TryGet(keys[k], out _)) failures.Add("duplicación: el coche movido sigue en la clave vieja");
                    keys[k] = moved;
                }
                if (step % 1000 != 999) continue;
                var saved = book.SaveLines().Select(l => l.Split(new[] { '=' }, 2)).ToDictionary(p => p[0], p => p[1]);
                book = new StashBook(() => null);
                book.Load(saved);
            }
            var end = keys.SelectMany(k => All(Box(k))).Concat(All(pack)).ToList();
            if (Census(end) != before) failures.Add("duplicación: coches");
        }

        // Cadáveres (sacar y devolver lo no cogido) y suelo (tirar, recoger, guardar y cargar).
        private static void CorpsesAndGround(IList<string> failures)
        {
            var random = new Random(8);
            var bodies = new CorpseStash<ItemStack>();
            var all = new List<ItemStack>();
            for (int i = 0; i < 100; i++)
            {
                var carried = Enumerable.Range(0, 3).Select(_ => Some(random)).Where(s => s != null).ToList();
                all.AddRange(carried);
                bodies.Store(i, carried);
            }
            var ground = new List<ItemStack>();
            var pack = new SlotInventory(40, 120f);
            string before = Census(all);
            for (int step = 0; step < 6000; step++)
            {
                var entries = bodies.Take(random.Next(100));
                if (bodies.Take(-1).Count != 0) failures.Add("duplicación: cadáver inexistente");
                var rest = entries.Where(e => random.Next(2) == 0 || !pack.TryAdd(e)).ToList();
                bodies.Store(1000 + step % 50, bodies.Take(1000 + step % 50).Concat(rest));
                if (pack.Take(random.Next(pack.Size), int.MaxValue) is ItemStack dropped) ground.Add(dropped);
                if (ground.Count > 0 && random.Next(2) == 0)
                {
                    int g = random.Next(ground.Count);
                    if (GroundRules.Take(ground[g], _ => false, pack)) ground.RemoveAt(g);
                }
                if (step % 900 != 899) continue;
                var lines = ground.Select(s => GroundRules.Write(s, 1f, 2f, 3f)).ToList();
                ground = new List<ItemStack>();
                foreach (var line in lines)
                    if (GroundRules.Read(line, out var stack, out _, out _, out _)) ground.Add(stack);
            }
            var left = Enumerable.Range(0, 1100).SelectMany(h => bodies.Take(h)).Concat(ground).Concat(All(pack));
            if (Census(left) != before) failures.Add("duplicación: cadáveres o suelo");
        }

        private static void Extras(IList<string> failures)
        {
            void Check(bool ok, string what) { if (!ok) failures.Add("extra: " + what); }
            Check(Wetness.Next(3, true) == 3 && Wetness.Next(0, false) == 0 && Wetness.Warmth(4, 2) == 3 && Wetness.Warmth(4, 1) == 4, "mojado");
            var key = ItemCatalog.Get("key_site");
            var roller = new LootRoller(new Random(1).NextDouble);
            Check(ItemSerializer.Read(ItemSerializer.Write(new ItemStack(key) { Charge = 7 })).Charge == 7, "llave de edificio");
            Check(ItemCatalog.Get("gun_case") != null && ItemCatalog.Get("mag_rifle") != null, "objetos nuevos");
        }

        public static void Run(IList<string> failures)
        {
            Vehicles(failures);
            CorpsesAndGround(failures);
            Extras(failures);
            var random = new Random(99);
            var store = new ContainerStore(() => 11);
            var keys = Enumerable.Range(0, 40).Select(i => "d#" + i).ToList();
            SlotInventory Box(ContainerStore s, string key) => s.Get(key, 0, ContainerKind.Box, LootPlace.Military, 1f);
            foreach (var key in keys) { Box(store, key); store.MarkModified(key); }
            var pack = new SlotInventory(30, 80f);
            string Census() => string.Join("|", keys.SelectMany(k => ItemSerializer.WriteAll(Box(store, k)))
                .Concat(ItemSerializer.WriteAll(pack)).Select(ItemSerializer.Read)
                .GroupBy(s => s.Def.Id + "/" + s.Condition + "/" + s.Charge).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => g.Key + "=" + g.Sum(s => s.Count)));

            string before = Census();
            for (int i = 0; i < 20000; i++)
            {
                var box = Box(store, keys[random.Next(keys.Count)]);
                bool take = random.Next(2) == 0;
                var from = take ? box : pack;
                StackTransfer.Move(from, take ? pack : box, random.Next(from.Size), random.Next(2) == 0 ? 1 : int.MaxValue);
                if (i % 2000 != 1999) continue;
                var saved = store.SaveLines.Select(l => l.Split(new[] { '=' }, 2)).ToDictionary(p => p[0], p => p[1]);
                var kept = ItemSerializer.WriteAll(pack).ToList();
                store = new ContainerStore(() => 11);
                store.Load(saved);
                pack.Clear();
                foreach (var text in kept) pack.TryAdd(ItemSerializer.Read(text));
            }
            if (Census() != before) failures.Add("duplicación: el total de objetos ha cambiado");
            if (before.Length == 0) failures.Add("duplicación: la prueba no tenía objetos");
        }
    }
}
