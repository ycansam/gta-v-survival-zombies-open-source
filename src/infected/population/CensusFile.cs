using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Infected
{
    /// <summary>El censo en disco, con la semilla de la partida: otra partida lo descarta.</summary>
    internal sealed class CensusFile
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private const int LoadedDelayMs = 20000;
        // Al cambiar la densidad se sube para repoblar de cero.
        private const string Version = " v=10";
        private readonly string _path;

        public CensusFile(string path) => _path = path;

        public void Load(Census census, int seed)
        {
            census.Reset();
            if (!File.Exists(_path)) return;
            var lines = File.ReadAllLines(_path);
            if (lines.Length == 0 || lines[0] != "seed=" + seed + Version) return;
            foreach (var parts in lines.Skip(1).Select(l => l.Split('|')))
            {
                var cell = parts[0].Split(';');
                if (parts.Length != 2 || cell.Length != 2 || !int.TryParse(cell[0], out int x) || !int.TryParse(cell[1], out int y)) continue;
                var block = census.Open((x, y));
                block.NextRegrow = Game.GameTime + LoadedDelayMs;
                foreach (var entry in parts[1].Split(' '))
                {
                    var f = entry.Split(';');
                    if (f.Length != 6
                        || !float.TryParse(f[0], NumberStyles.Float, Invariant, out float px)
                        || !float.TryParse(f[1], NumberStyles.Float, Invariant, out float py)
                        || !float.TryParse(f[2], NumberStyles.Float, Invariant, out float pz)
                        || !int.TryParse(f[3], out int kind)) continue;
                    block.Waiting.Add(new Sleeper
                    {
                        At = new Vector3(px, py, pz), Kind = kind < Census.Kinds.Length ? kind : -1,
                        Placed = f[4] == "1", Dormant = f[5] == "1",
                    });
                }
            }
        }

        public void Delete()
        {
            try { File.Delete(_path); }
            catch (IOException) { }
            catch (System.UnauthorizedAccessException) { }
        }

        /// <param name="embodied">Los que ahora tienen cuerpo, que también se guardan.</param>
        public void Save(Census census, int seed, IEnumerable<Sleeper> embodied)
        {
            var walking = embodied.ToLookup(s => Census.Of(s.At));
            var cells = census.Blocks.Select(b => b.Key).Union(walking.Select(g => g.Key));
            var lines = new List<string> { "seed=" + seed + Version };
            foreach (var id in cells)
            {
                var waiting = census.TryGet(id, out var block) ? block.Waiting : Enumerable.Empty<Sleeper>();
                lines.Add(id.X + ";" + id.Y + "|" + string.Join(" ", waiting.Concat(walking[id]).Select(Text)));
            }
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllLines(_path, lines.ToArray());
            }
            catch (IOException) { }
        }

        private static string Text(Sleeper s) => string.Format(Invariant, "{0:0.0};{1:0.0};{2:0.0};{3};{4};{5}",
            s.At.X, s.At.Y, s.At.Z, s.Kind, s.Placed ? 1 : 0, s.Dormant ? 1 : 0);
    }
}
