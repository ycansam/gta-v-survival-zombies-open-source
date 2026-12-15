using UltimoRefugio.Events;
using UltimoRefugio.Refuges;
using System.Collections.Generic;
using UltimoRefugio.Resources;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Saves
{
    /// <summary>Vuelca la partida guardada en los sistemas.</summary>
    internal static class GameLoader
    {
        public static void Load(Dictionary<string, string> data, Inventory inventory, Needs needs, Community community, Refuge refuge, Nests nests)
        {
            inventory.Food = SaveFile.Number(data, "food", inventory.Food);
            inventory.Medicine = SaveFile.Number(data, "medicine", inventory.Medicine);
            inventory.Materials = SaveFile.Number(data, "materials", inventory.Materials);
            inventory.Water = SaveFile.Number(data, "water", inventory.Water);
            inventory.Fuel = SaveFile.Number(data, "fuel", inventory.Fuel);
            needs.Food = SaveFile.Number(data, "hunger", 100);
            needs.Water = SaveFile.Number(data, "thirst", 100);
            foreach (var entry in SaveFile.List(data, "members"))
            {
                var parts = entry.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[1], out int skill))
                    community.Members.Add(new Member(parts[0], (Skill)skill));
            }
            community.Cheer(SaveFile.Number(data, "morale", community.Morale) - community.Morale);
            foreach (var entry in SaveFile.List(data, "nests"))
                if (int.TryParse(entry, out int nest)) nests.Burned.Add(nest);
            var home = SaveFile.Point(data, "refuge");
            if (home.HasValue) refuge.Place(home.Value, SaveFile.Number(data, "level", 0));
        }
    }
}
