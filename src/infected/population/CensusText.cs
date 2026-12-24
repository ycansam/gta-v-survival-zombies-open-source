using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Saves;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// El censo como texto, con la semilla de la partida: cada zona visitada y los que quedan en ella. Los muertos no
    /// están, y una zona vacía se apunta igual para que no se vuelva a poblar de golpe. Sin tipos del juego.
    /// </summary>
    internal static class CensusText
    {
        // Censo de un guardado exacto: al cargar no se rellenan los huecos (serían muertos que vuelven).
        private const string Exact = "exacto";
        // Al cambiar la densidad se sube para repoblar de cero.
        private const string Version = " v=10";

        public static List<string> Write(int seed, IEnumerable<((int X, int Y) Cell, IEnumerable<SleeperRecord> Sleepers)> cells)
        {
            var lines = new List<string> { "seed=" + seed + Version, Exact };
            lines.AddRange(cells.Select(c => c.Cell.X + ";" + c.Cell.Y + "|" + string.Join(" ", c.Sleepers.Select(s => s.Write()))));
            return lines;
        }

        /// <returns>Falso si es de otra partida o de otra densidad.</returns>
        public static bool Read(IList<string> lines, int seed, out bool exact,
            out List<((int X, int Y) Cell, List<SleeperRecord> Sleepers)> cells)
        {
            exact = false;
            cells = new List<((int, int), List<SleeperRecord>)>();
            if (lines.Count == 0 || lines[0] != "seed=" + seed + Version) return false;
            exact = lines.Count > 1 && lines[1] == Exact;
            var known = new HashSet<string>();
            foreach (var parts in lines.Skip(1).Select(l => l.Split('|')))
            {
                var cell = parts[0].Split(';');
                if (parts.Length != 2 || cell.Length != 2 || !int.TryParse(cell[0], out int x) || !int.TryParse(cell[1], out int y)) continue;
                var sleepers = new List<SleeperRecord>();
                foreach (var entry in parts[1].Split(' '))
                {
                    if (!(SleeperRecord.Read(entry) is SleeperRecord r)) continue;
                    if (r.Id == null) r.Id = PersistentId.New('z');
                    if (known.Add(r.Id)) sleepers.Add(r);
                }
                cells.Add(((x, y), sleepers));
            }
            return true;
        }
    }
}
