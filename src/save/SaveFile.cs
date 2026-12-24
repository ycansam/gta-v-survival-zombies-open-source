using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA.Math;
using UltimoRefugio.Resources;
using UltimoRefugio.Items;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Saves
{
    /// <summary>La partida del mod: secciones clave/valor que cada sistema escribe y lee; el disco lo lleva <see cref="SaveStore"/>.</summary>
    internal sealed class SaveFile
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private readonly SaveStore _store;

        public SaveFile(string path) => _store = new SaveStore(path, Diagnostics.StuckLog.Trace);

        public Dictionary<string, string> Read() => _store.Read();

        /// <summary>Una partida del formato antiguo pasa al nuevo al abrirla.</summary>
        public void Migrate() => _store.Migrate();

        public void Write(Inventory inventory, Needs needs, Community community, Vector3? refuge, int level,
            IEnumerable<int> nests, IEnumerable<string> player)
        {
            var lines = new List<string>
            {
                $"cap={inventory.Slots.Size};{inventory.Slots.MaxWeight.ToString(Invariant)}",
                "slots=" + string.Join(",", Items.ItemSerializer.WriteAll(inventory.Slots)),
                $"hunger={(int)needs.Food}", $"thirst={(int)needs.Water}",
                $"morale={community.Morale}", $"level={level}",
                "members=" + string.Join(",", community.Members.Select(m => $"{m.Name}:{(int)m.Skill}")),
                "nests=" + string.Join(",", nests),
            };
            if (refuge is Vector3 r)
                lines.Add(string.Format(Invariant, "refuge={0};{1};{2}", r.X, r.Y, r.Z));
            lines.AddRange(player);
            _store.Write(SaveCodec.FromLines(lines));
        }

        public static int Number(Dictionary<string, string> data, string key, int fallback) =>
            data.TryGetValue(key, out var text) && int.TryParse(text, out int value) ? value : fallback;

        public static string[] List(Dictionary<string, string> data, string key) =>
            data.TryGetValue(key, out var text) ? text.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries) : new string[0];

        public static Vector3? Point(Dictionary<string, string> data, string key)
        {
            if (!data.TryGetValue(key, out var text)) return null;
            var parts = text.Split(';');
            if (parts.Length != 3 || !float.TryParse(parts[0], NumberStyles.Float, Invariant, out float x)
                || !float.TryParse(parts[1], NumberStyles.Float, Invariant, out float y)
                || !float.TryParse(parts[2], NumberStyles.Float, Invariant, out float z)) return null;
            return new Vector3(x, y, z);
        }
    }
}
