using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Math;
using UltimoRefugio.Infected;
using UltimoRefugio.Items;
using UltimoRefugio.Memory;
using UltimoRefugio.Saves;
using UltimoRefugio.Saves.Corpses;

namespace PersistSim
{
    /// <summary>Ids, muertos que no reaparecen, vehículos y caducidad del suelo.</summary>
    internal static class WorldChecks
    {
        public static void Run(Action<bool, string> check)
        {
            Ids(check);
            Dead(check);
            Cars(check);
            Ground(check);
        }

        private static void Ids(Action<bool, string> check)
        {
            var ids = Enumerable.Range(0, 20000).Select(_ => PersistentId.New('z')).ToList();
            check(ids.Distinct().Count() == ids.Count, "ids repetidos");
            string entry = PersistentId.Tag("a;b:c", "i123");
            check(PersistentId.Untag(ref entry, 'i') == "i123" && entry == "a;b:c", "el id no se separa de la entrada");
            check(PersistentId.Untag(ref entry, 'i').StartsWith("i") && entry == "a;b:c", "una entrada antigua pierde datos");
            var corpse = new CorpseRecord { Model = 5 };
            check(CorpseRecord.Read(corpse.Write()).Id == corpse.Id, "el cadáver cambia de id");
            check(CorpseRecord.Read(corpse.Write().Substring(0, corpse.Write().LastIndexOf(';'))) != null, "no lee un cadáver antiguo");
        }

        private static void Dead(Action<bool, string> check)
        {
            var horde = Enumerable.Range(0, 6).Select(i => new SleeperRecord
            {
                Id = PersistentId.New('z'), X = i, Y = 2, Z = 30, Kind = 1, Placed = true,
                Body = new SleeperBody
                {
                    Model = -5, Heading = 90, Health = 60 + i, MaxHealth = 200, Mood = (SleeperMood)(i % 4),
                    HomeX = 10, HomeY = 20, HomeZ = 30, GoalX = 40, GoalY = 50, GoalZ = 30,
                },
            }).ToList();
            var alive = horde.Where((_, i) => i % 2 == 0).ToList();
            var empty = Enumerable.Empty<SleeperRecord>();
            var lines = CensusText.Write(9, new[] { ((4, 43), (IEnumerable<SleeperRecord>)alive), ((5, 41), empty) });
            check(CensusText.Read(lines, 9, out bool exact, out var cells) && exact, "el censo guardado no se lee como exacto");
            var back = cells.SelectMany(c => c.Sleepers).ToList();
            check(back.Select(s => s.Id).SequenceEqual(alive.Select(s => s.Id)), "los muertos reaparecen o cambian los ids");
            check(back.Select(s => s.Write()).SequenceEqual(alive.Select(s => s.Write())), "salud, ánimo, casa o destino no vuelven igual");
            check(back[1].Body.Value.Mood == SleeperMood.Searching && back[1].Body.Value.HomeY == 20, "se pierde el ánimo o la casa");
            check(cells.Any(c => c.Cell.X == 5 && c.Sleepers.Count == 0), "una zona limpia se olvida y se poblaría entera");
            check(RegrowRules.ToAdd(!exact, 8, 0, 0, false, true) == 0, "cargar repone lo que mataste");
            check(RegrowRules.ToAdd(false, 8, 0, 0, true, false) == 0, "repone al lado del jugador");
            check(RegrowRules.ToAdd(false, 8, 0, 0, true, true) == 1, "la reposición normal no va de uno en uno");
            check(RegrowRules.ToAdd(false, 3, 2, 1, true, true) == 0, "repone por encima del cupo");
            var doubled = CensusText.Write(9, new[] { ((4, 43), (IEnumerable<SleeperRecord>)alive), ((4, 44), (IEnumerable<SleeperRecord>)alive) });
            CensusText.Read(doubled, 9, out _, out cells);
            check(cells.Sum(c => c.Sleepers.Count) == alive.Count, "un id repetido duplica al infectado");
            check(!CensusText.Read(lines, 10, out _, out _), "admite el censo de otra partida");
            check(SleeperRecord.Read("1.0;2.0;3.0;0;1;0;-55;270;80;200") is SleeperRecord old && old.Body.Value.Health == 80
                && old.Body.Value.Mood == SleeperMood.Calm, "no lee un apunte anterior");
        }

        private static void Cars(Action<bool, string> check)
        {
            var state = new CarState
            {
                Engine = 320.5f, Body = 400, Tank = 900, Dirt = 12, OriginX = -5.5f, OriginY = 8, EngineOn = true, Driven = true,
                Lock = 2, Windows = 5, DoorsBroken = 2, DoorsOpen = 16, Tyres = 33,
            };
            var car = new CarRecord { Id = "u1", Model = -99, Position = new Vector3(1, 2, 3), Heading = 45, Fuel = 17, Life = 55, State = state };
            var back = CarRecord.Parse(car.Serialize());
            check(!car.Serialize().Contains(",") && back != null && back.Serialize() == car.Serialize()
                && back.State.Value.Tyres == 33 && back.State.Value.EngineOn, "el vehículo no vuelve igual");
            var old = CarRecord.Parse("m1|-99|1;2;3;4|20|80|0|");
            check(old != null && !old.State.HasValue && old.Life == 80, "no lee un coche antiguo");
            var before = new CarState { Engine = 1000, Body = 1000 };
            var bump = before;
            bump.Body = 960;
            check(!bump.Worsened(before), "un golpe leve cuenta como destrozo");
            var burst = before;
            burst.Tyres = 1;
            var wrecked = before;
            wrecked.Destroyed = true;
            check(burst.Worsened(before) && wrecked.Worsened(before), "no nota un coche estropeado sin moverlo");
        }

        private static void Ground(Action<bool, string> check)
        {
            var stack = new ItemStack(ItemCatalog.Get("bandage"), 2);
            string world = GroundRules.Write(stack, 1, 2, 3);
            check(GroundRules.Read(world, out _, out _, out _, out _, out double left) && double.IsPositiveInfinity(left),
                "el botín del mundo vuelve con caducidad");
            var forever = new GroundLife(left);
            check(!forever.Elapse(36000, false) && !forever.Temporary, "el botín del mundo caduca");
            var dropped = new GroundLife();
            check(GroundRules.Read(GroundRules.Write(stack, 1, 2, 3, 125.5), out _, out _, out _, out _, out left) && left == 125.5,
                "lo soltado pierde su plazo");
            check(dropped.Temporary && dropped.Elapse(600, false), "lo soltado no caduca a los 10 minutos");
            check(GroundRules.Read(ItemSerializer.Write(stack) + ":1;2;3;40", out _, out _, out _, out _, out left)
                && double.IsPositiveInfinity(left), "el suelo de una partida antigua se sigue borrando");
            var items = new[] { "mundo1", "soltado", "llave" };
            check(GroundCap.Victim(items, i => i != "llave", i => i == "soltado") == "soltado", "con el tope cae botín antes que lo soltado");
            check(GroundCap.Victim(items, i => i != "llave", i => false) == "mundo1", "con el tope no cae el más antiguo");
        }
    }
}
