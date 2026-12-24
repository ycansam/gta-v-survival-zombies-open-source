using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UltimoRefugio.Events.Bandits.Census
{
    /// <summary>El censo como texto de la partida. La marca de versión distingue «todos muertos» de «partida sin censo».</summary>
    internal static class BanditCensusCodec
    {
        private const string Version = "v1";
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public static string Write(BanditCensus census) => !census.Ready ? ""
            : string.Join(",", new[] { Version }.Concat(census.Groups.Select(Entry)));

        /// <summary>Falso si la partida no traía censo: queda por repartir.</summary>
        public static bool Read(BanditCensus census, IEnumerable<string> entries)
        {
            census.Clear();
            var list = entries.ToList();
            if (list.Count == 0 || list[0] != Version) return false;
            foreach (var f in list.Skip(1).Select(e => e.Split(';')))
            {
                if (f.Length != 10 || !int.TryParse(f[0], out int id) || !Number(f[1], out float x) || !Number(f[2], out float y)
                    || !Number(f[3], out float z) || !Number(f[4], out float heading) || !int.TryParse(f[5], out int size)
                    || !int.TryParse(f[6], out int rarity) || !int.TryParse(f[7], out int cars)) continue;
                if (size <= 0 || rarity < 0 || rarity >= Config.BanditSettings.RarityNames.Length) continue;
                census.Add(new BanditGroupEntry
                {
                    Id = id, X = x, Y = y, Z = z, Heading = heading, Size = size, Rarity = rarity, Cars = cars,
                    Patrol = f[8] == "1", Leader = f[9] == "1",
                });
            }
            census.Ready = true;
            return true;
        }

        private static string Entry(BanditGroupEntry g) => string.Format(Invariant, "{0};{1:0.0};{2:0.0};{3:0.0};{4:0};{5};{6};{7};{8};{9}",
            g.Id, g.X, g.Y, g.Z, g.Heading, g.Size, g.Rarity, g.Cars, g.Patrol ? 1 : 0, g.Leader ? 1 : 0);

        private static bool Number(string text, out float value) =>
            float.TryParse(text, NumberStyles.Float, Invariant, out value);
    }
}
