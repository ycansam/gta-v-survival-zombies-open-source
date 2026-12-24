using System.Collections.Generic;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Infected
{
    /// <summary>Pasa el censo a <see cref="CensusText"/> y viceversa; las partidas antiguas lo tienen en un archivo suelto.</summary>
    internal sealed class CensusFile
    {
        private const int LoadedDelayMs = 20000, SnapshotDelayMs = 60000;
        private readonly string _path;

        public CensusFile(string path) => _path = path;

        /// <param name="saved">El censo que viaja dentro de la partida; en las antiguas va vacío y se lee el archivo suelto.</param>
        /// <returns>Verdadero si es la foto exacta de un guardado.</returns>
        public bool Load(Census census, int seed, string saved)
        {
            census.Reset();
            var lines = !string.IsNullOrEmpty(saved) ? saved.Split('\n')
                : File.Exists(_path) ? File.ReadAllLines(_path) : new string[0];
            if (!CensusText.Read(lines, seed, out bool exact, out var cells)) return false;
            foreach (var (cell, sleepers) in cells)
            {
                var block = census.Open(cell);
                block.NextRegrow = Game.GameTime + (exact ? SnapshotDelayMs : LoadedDelayMs);
                block.Waiting.AddRange(sleepers.Select(r => new Sleeper
                {
                    Id = r.Id, At = new Vector3(r.X, r.Y, r.Z), Kind = r.Kind < Census.Kinds.Length ? r.Kind : -1,
                    Placed = r.Placed, Dormant = r.Dormant, Body = r.Body,
                }));
            }
            return exact;
        }

        /// <param name="embodied">Los que ahora tienen cuerpo, que también se guardan.</param>
        public string Write(Census census, int seed, IEnumerable<Sleeper> embodied)
        {
            var walking = embodied.ToLookup(s => Census.Of(s.At));
            var cells = census.Blocks.Select(b => b.Key).Union(walking.Select(g => g.Key));
            return string.Join("\n", CensusText.Write(seed, cells.Select(id => (id,
                (census.TryGet(id, out var block) ? block.Waiting : Enumerable.Empty<Sleeper>()).Concat(walking[id]).Select(Record)))));
        }

        private static SleeperRecord Record(Sleeper s) => new SleeperRecord
        {
            Id = s.Id, X = s.At.X, Y = s.At.Y, Z = s.At.Z, Kind = s.Kind, Placed = s.Placed, Dormant = s.Dormant, Body = s.Body,
        };
    }
}
