using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Saves.Roster;

namespace LootSim
{
    /// <summary>La gente guardada vuelve igual tras pasar por la partida (una línea de entradas separadas por comas).</summary>
    internal static class WorldChecks
    {
        public static void Run(List<string> failures)
        {
            var actor = new ActorRecord { Model = -1686040670, X = -1590.25f, Y = 2795.5f, Z = 17f, Heading = 271.125f,
                Health = 350, MaxHealth = 600, Armor = 40, Weapon = 2210333304u, Car = 1, Seat = -1, Group = 2, Accuracy = 35 };
            var car = new VehicleRecord { Model = 989381445, X = 1.5f, Y = -2f, Z = 30f, Heading = 90f, Engine = -12.5f, Body = 800f };
            var group = new GroupRecord("Bandidos (élite)", "1");
            group.Actors.Add(actor);
            group.Actors.Add(actor);
            group.Vehicles.Add(car);
            var line = GroupRecord.Line("encounters", new[] { group, new GroupRecord("Base militar: puerto") });
            var back = GroupRecord.List(line.Substring(line.IndexOf('=') + 1).Split(','));
            if (back.Count != 2 || back[0].Head[0] != "Bandidos (élite)" || back[0].Actors.Count != 2 || back[0].Vehicles.Count != 1
                || !back[0].Actors[0].Equals(actor) || !back[0].Vehicles[0].Equals(car) || back[1].Actors.Count != 0)
                failures.Add("guardado de personajes: no vuelve igual: " + line);
            if (GroupRecord.List(new[] { "roto", "a!1/2!" }).Sum(g => g.Actors.Count) != 0)
                failures.Add("guardado de personajes: entrada dañada no descartada");
        }
    }
}
