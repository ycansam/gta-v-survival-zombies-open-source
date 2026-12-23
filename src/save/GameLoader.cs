using UltimoRefugio.Events;
using UltimoRefugio.Refuges;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Resources;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Saves
{
    /// <summary>Vuelca la partida guardada en los sistemas.</summary>
    internal static class GameLoader
    {
        public static void Load(Dictionary<string, string> data, Inventory inventory, Needs needs, Community community, Refuge refuge, Nests nests)
        {
            Inventory(data, inventory);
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
                if (int.TryParse(entry, out int nest) && nest >= 0 && nest < UltimoRefugio.Config.NestSites.Count) nests.Burned.Add(nest);
            nests.RestoreBreeders(SaveFile.List(data, "nestbreeders"));
            var home = SaveFile.Point(data, "refuge");
            if (home.HasValue) refuge.Place(home.Value, SaveFile.Number(data, "level", 0));
        }

        // Partidas viejas guardaban contadores; las nuevas, los huecos con su cantidad.
        private static void Inventory(Dictionary<string, string> data, Resources.Inventory inventory)
        {
            if (!data.ContainsKey("slots"))
            {
                inventory.Food = SaveFile.Number(data, "food", inventory.Food);
                inventory.Medicine = SaveFile.Number(data, "medicine", inventory.Medicine);
                inventory.Materials = SaveFile.Number(data, "materials", inventory.Materials);
                inventory.Water = SaveFile.Number(data, "water", inventory.Water);
                inventory.Fuel = SaveFile.Number(data, "fuel", inventory.Fuel);
                return;
            }
            var cap = data.TryGetValue("cap", out var text) ? text.Split(';') : new string[0];
            if (cap.Length == 2 && int.TryParse(cap[0], out int slots)
                && float.TryParse(cap[1], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float weight))
                inventory.Resize(slots, weight);
            inventory.Slots.Clear();
            foreach (var stack in SaveFile.List(data, "slots").Select(Items.ItemSerializer.Read).Where(s => s != null))
                inventory.Slots.TryAdd(stack);
        }
    }
}
