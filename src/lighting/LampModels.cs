using System.Collections.Generic;
using GTA;

namespace UltimoRefugio.Lighting
{
    /// <summary>Catálogo de modelos de luz del mapa (los del barrido tools\mappack\barrido-actual.csv) y su tipo.</summary>
    internal static class LampModels
    {
        public sealed class Entry
        {
            public readonly int Hash;
            public readonly LampKind Kind;
            public Entry(string name, LampKind kind) { Hash = (int)Game.GenerateHash(name); Kind = kind; }
        }

        public static readonly IReadOnlyList<Entry> All = Build();

        private static List<Entry> Build()
        {
            var list = new List<Entry>();
            foreach (string n in new[] { "prop_streetlight_01", "prop_streetlight_01b", "prop_streetlight_03c", "prop_streetlight_03d", "prop_streetlight_05",
                "prop_streetlight_07a", "prop_streetlight_07b", "prop_streetlight_08", "prop_streetlight_11a", "prop_streetlight_11b", "prop_streetlight_11c",
                "prop_streetlight_14a", "prop_chall_lamp_02" })
                list.Add(new Entry(n, LampKind.Street));
            foreach (string n in new[] { "prop_traffic_01a", "prop_traffic_01b", "prop_traffic_01d", "prop_traffic_03b" })
                list.Add(new Entry(n, LampKind.Signal));
            foreach (string n in new[] { "prop_wall_light_01a", "prop_wall_light_02a", "prop_wall_light_03a", "prop_wall_light_04a", "prop_wall_light_05a",
                "prop_wall_light_05c", "prop_wall_light_06a", "prop_wall_light_07a", "prop_wall_light_08a", "prop_wall_light_09a", "prop_wall_light_09c",
                "prop_wall_light_11", "prop_wall_light_12a", "prop_wall_light_13a", "prop_wall_light_14a", "prop_wall_light_16c", "prop_wall_light_16e",
                "prop_wall_light_17a", "prop_wall_light_17b" })
                list.Add(new Entry(n, LampKind.Wall));
            return list;
        }
    }
}
