using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GTA.Math;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>
    /// Dónde quedó cada edificio la primera vez: al recargar se levanta igual. Si el plano cambia un
    /// solar, ese se vuelve a medir.
    /// </summary>
    internal sealed class TownMemory
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private readonly string _path;
        // Valor vacío: no cupo y se queda sin construir.
        private readonly Dictionary<string, string> _spots = new Dictionary<string, string>();

        public TownMemory(string path)
        {
            _path = path;
            if (!File.Exists(path)) return;
            foreach (var line in File.ReadAllLines(path))
            {
                int cut = line.LastIndexOf('|');
                if (cut > 0) _spots[line.Substring(0, cut)] = line.Substring(cut + 1);
            }
        }

        public static string Key(Vector3 town, Lot lot) =>
            string.Format(Invariant, "{0:0};{1:0}|{2}|{3};{4}", town.X, town.Y, lot.Plan.Name, lot.X, lot.Y);

        /// <summary>Falso si nunca se ha decidido; con spot nulo, se omitió.</summary>
        public bool TryGet(string key, out (Vector2 At, float Heading)? spot)
        {
            spot = null;
            if (!_spots.TryGetValue(key, out var value)) return false;
            var parts = value.Split(';');
            if (parts.Length == 3
                && float.TryParse(parts[0], NumberStyles.Float, Invariant, out float x)
                && float.TryParse(parts[1], NumberStyles.Float, Invariant, out float y)
                && float.TryParse(parts[2], NumberStyles.Float, Invariant, out float heading))
                spot = (new Vector2(x, y), heading);
            return true;
        }

        public void Keep(string key, PlacedLot placed)
        {
            _spots[key] = placed == null ? ""
                : string.Format(Invariant, "{0};{1};{2}", placed.At.X, placed.At.Y, placed.Heading);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllLines(_path, _spots.Select(p => p.Key + "|" + p.Value).ToArray());
            }
            catch (IOException) { }
        }
    }
}
