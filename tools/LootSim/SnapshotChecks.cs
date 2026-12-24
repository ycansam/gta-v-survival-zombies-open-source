using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Events.Supply;
using UltimoRefugio.Infected;
using UltimoRefugio.Items;
using UltimoRefugio.Memory;
using UltimoRefugio.Saves.Corpses;

namespace LootSim
{
    /// <summary>Cadáveres, infectados y cajas de suceso vuelven del guardado tal como estaban.</summary>
    internal static class SnapshotChecks
    {
        public static void Run(List<string> failures)
        {
            void Check(bool ok, string what)
            {
                if (!ok) failures.Add("mundo guardado: " + what);
            }

            Corpses(Check);
            Sleepers(Check);
            Crate(Check);
            Surroundings(Check);
        }

        private static void Surroundings(System.Action<bool, string> check)
        {
            var near = SceneRules.Nearest(new[] { 41f, 30f, 2f, 12f }, d => d, 2, SceneRules.PhotoRadius);
            check(near.SequenceEqual(new[] { 2f, 12f }), "la foto no se queda con los vehículos más cercanos");
            check(SceneRules.Nearest(new[] { 41f }, d => d, SceneRules.PhotoCap, SceneRules.PhotoRadius).Count == 0, "la foto pasa del radio");
            check(SceneRules.RaiseRadius >= SceneRules.PhotoRadius, "se apunta más lejos de lo que se levanta");
            var order = SceneRules.EvictionOrder(new[] { "mio-viejo", "foto-nueva", "foto-vieja", "mio-nuevo" }, k => k.StartsWith("foto"),
                k => k.EndsWith("vieja") || k.EndsWith("viejo") ? 1 : 2).ToArray();
            check(order.SequenceEqual(new[] { "foto-vieja", "foto-nueva", "mio-viejo", "mio-nuevo" }), "el tope olvida un coche del jugador antes que uno de foto");
            var look = CarLook.Read(new CarLook { Pitch = -1.5f, Roll = 82.25f, Primary = 12, Secondary = 111 }.Write());
            check(look.HasValue && look.Value.Roll == 82.25f && look.Value.Pitch == -1.5f && look.Value.Primary == 12 && look.Value.Secondary == 111,
                "la postura o el color del coche no vuelven igual");
            check(!CarLook.Read("").HasValue && !new CarLook { Pitch = 1f }.Write().Contains("|"), "admite una postura vacía o rompe la línea");
            check(SceneRules.Tilted(0f, 80f) && !SceneRules.Tilted(1f, -2f), "no distingue un coche volcado");
            check(SceneRules.CreatedElsewhere("u1-0", true) == "u1-0" && SceneRules.CreatedElsewhere("u1-0", false) == "u1-0"
                && SceneRules.CreatedElsewhere("mision-furgo", false) == null && SceneRules.CreatedElsewhere(null, true) == null,
                "el vehículo en el que se iba saldría dos veces o ninguna");
        }

        private static void Corpses(System.Action<bool, string> check)
        {
            var corpse = new CorpseRecord { Model = -1686040670, X = -10.5f, Y = 20.25f, Z = 30f, Heading = 90f, AgeSeconds = 42,
                IsBandit = true, WasRewarded = true };
            corpse.Items.Add(new ItemStack(ItemCatalog.Get("bandage"), 2));
            corpse.Guns.Add((2210333304u, 7));
            corpse.Carried.Add(453432689u);
            string text = corpse.Write();
            var back = CorpseRecord.Read(text);
            check(!text.Contains(",") && back != null && back.Write() == text, "el cadáver no vuelve igual: " + text);
            check(back != null && back.IsBandit && !back.WasSearched && back.Items.Single().Count == 2 && back.Guns.Single().Ammo == 7,
                "se pierde botín o marcas del cadáver");
            var empty = new CorpseRecord { Model = 1, WasSearched = true };
            back = CorpseRecord.Read(empty.Write());
            check(back != null && back.WasSearched && back.Items.Count + back.Guns.Count + back.Carried.Count == 0,
                "lo saqueado reaparece");
            check(CorpseRecord.Read("roto;1;2") == null, "admite un cadáver dañado");
            var near = CorpseRecord.Nearest(new[] { 300f, 5f, 40f, 12f }, d => d, 2, 250f);
            check(near.SequenceEqual(new[] { 5f, 12f }), "el tope no se queda con los más cercanos");
        }

        private static void Sleepers(System.Action<bool, string> check)
        {
            var sleeper = new SleeperRecord { X = 1.5f, Y = -2f, Z = 30f, Kind = 2, Placed = true,
                Body = new SleeperBody { Model = -55, Heading = 270f, Health = 80, MaxHealth = 200 } };
            var back = SleeperRecord.Read(sleeper.Write());
            check(back.HasValue && back.Value.Write() == sleeper.Write() && back.Value.Body.Value.Health == 80, "el infectado no vuelve igual");
            back = SleeperRecord.Read("1.0;2.0;3.0;0;1;0");
            check(back.HasValue && !back.Value.Body.HasValue && back.Value.Placed, "no lee un censo antiguo");
            check(!SleeperRecord.Read("1;2").HasValue, "admite un apunte dañado");
        }

        private static void Crate(System.Action<bool, string> check)
        {
            var box = new SlotInventory(12, 120f);
            box.TryAdd(new ItemStack(ItemCatalog.Get("bandage"), 3));
            var crate = new SupplyCrateRecord { Kind = 1, X = 5f, Y = 6f, Z = 7f, Heading = 8f, SecondsLeft = 90, Box = box };
            var back = SupplyCrateRecord.Read(crate.Write(), 3);
            check(back != null && back.Write() == crate.Write() && !crate.Write().Contains(","), "la caja de suceso no vuelve igual");
            box.Clear();
            back = SupplyCrateRecord.Read(crate.Write(), 3);
            check(back != null && back.Box.Weight <= 0f, "lo cogido de la caja reaparece");
        }
    }
}
