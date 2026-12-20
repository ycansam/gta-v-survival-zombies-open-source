using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace UltimoRefugio.Decor
{
    /// <summary>Los modelos verificados (partida\modelos.txt, líneas tipo;nombre;ancho;fondo;alto).</summary>
    internal sealed class DecorModels
    {
        private readonly string _path;
        private readonly Dictionary<DecorKind, List<string>> _valid = new Dictionary<DecorKind, List<string>>();

        private readonly Dictionary<string, float[]> _dims = new Dictionary<string, float[]>();
        private readonly Dictionary<DecorKind, List<string>> _low = new Dictionary<DecorKind, List<string>>();
        private readonly Dictionary<DecorKind, List<string>> _small = new Dictionary<DecorKind, List<string>>();

        private readonly Dictionary<(DecorKind, float), List<string>> _bounded = new Dictionary<(DecorKind, float), List<string>>();
        private readonly Dictionary<(DecorKind, float, string), List<string>> _filtered = new Dictionary<(DecorKind, float, string), List<string>>();
        private readonly Dictionary<DecorKind, List<string>> _large = new Dictionary<DecorKind, List<string>>();

        public DecorModels(string path) => _path = path;

        public bool Ready { get; private set; }

        public bool FileExists => File.Exists(_path);

        /// <summary>Lee el fichero; sin él no hay modelos y hay que verificarlos.</summary>
        public void Load()
        {
            _valid.Clear();
            _dims.Clear();
            _low.Clear();
            _small.Clear();
            _bounded.Clear();
            _filtered.Clear();
            _large.Clear();
            Ready = false;
            if (!File.Exists(_path)) return;
            foreach (var line in File.ReadAllLines(_path))
            {
                if (line.StartsWith("#") || line.Trim().Length == 0) continue;
                var p = line.Split(';');
                if (p.Length < 2 || !System.Enum.TryParse(p[0], out DecorKind kind)) continue;
                if (!_valid.TryGetValue(kind, out var list)) _valid[kind] = list = new List<string>();
                list.Add(p[1]);
                Classify(kind, p);
            }
            Ready = true;
        }

        private void Classify(DecorKind kind, string[] p)
        {
            if (p.Length < 5) return;
            var c = System.Globalization.CultureInfo.InvariantCulture;
            if (!float.TryParse(p[2], System.Globalization.NumberStyles.Float, c, out float w) || !float.TryParse(p[3], System.Globalization.NumberStyles.Float, c, out float d)
                || !float.TryParse(p[4], System.Globalization.NumberStyles.Float, c, out float h)) return;
            _dims[p[1]] = new[] { w, d, h };
            if (h <= 1.5f) Add(_low, kind, p[1]);
            bool smallKind = kind == DecorKind.Litter || kind == DecorKind.Bag || kind == DecorKind.Bin || kind == DecorKind.Pile;
            if (smallKind && w <= 1.2f && d <= 1.2f && h <= 1.2f) Add(_small, kind, p[1]);
        }

        private static void Add(Dictionary<DecorKind, List<string>> map, DecorKind kind, string name)
        {
            if (!map.TryGetValue(kind, out var list)) map[kind] = list = new List<string>();
            list.Add(name);
        }

        /// <summary>Pequeño y empujable: Litter, Bag, Bin o Pile de hasta 1,2 m por lado.</summary>
        public bool IsMobile(DecorKind kind, string name) => _small.TryGetValue(kind, out var list) && list.Contains(name);

        public void Forget()
        {
            Ready = false;
            _valid.Clear();
            if (File.Exists(_path)) File.Delete(_path);
        }

        public int Count => _valid.Values.Sum(l => l.Count);

        /// <summary>El modelo número pick (módulo los válidos); nulo si no hay ninguno de ese tipo. maxSide acota ancho y fondo.</summary>
        public string Pick(DecorKind kind, int pick, bool lowOnly = false, float maxSide = 0f, float minHeight = 0f, string prefix = null, bool meadow = false)
        {
            var special = meadow && kind == DecorKind.Grass ? Large(kind) : minHeight > 0f || !string.IsNullOrEmpty(prefix) ? Filtered(kind, minHeight, prefix) : null;
            if (special != null && special.Count > 0) return special[(pick & int.MaxValue) % special.Count];
            List<string> list;
            if (maxSide > 0f) list = Bounded(kind, maxSide);
            else if (!(lowOnly ? _low : _valid).TryGetValue(kind, out list)) return null;
            return list != null && list.Count > 0 ? list[(pick & int.MaxValue) % list.Count] : null;
        }

        public bool Has(DecorKind kind) => _valid.TryGetValue(kind, out var list) && list.Count > 0;

        /// <summary>Las 3 mayores (ancho x fondo) de alto hasta 1,6 m: cubren más superficie con menos piezas.</summary>
        private List<string> Large(DecorKind kind)
        {
            if (_large.TryGetValue(kind, out var cached)) return cached;
            var list = _valid.TryGetValue(kind, out var all)
                ? all.Where(n => _dims.TryGetValue(n, out var d) && d[2] <= 1.6f).OrderByDescending(n => _dims[n][0] * _dims[n][1]).Take(3).ToList() : new List<string>();
            _large[kind] = list;
            return list;
        }

        private List<string> Filtered(DecorKind kind, float minHeight, string prefix)
        {
            var key = (kind, minHeight, prefix ?? "");
            if (_filtered.TryGetValue(key, out var cached)) return cached;
            var list = _valid.TryGetValue(kind, out var all)
                ? all.Where(n => (string.IsNullOrEmpty(prefix) || n.StartsWith(prefix)) && (minHeight <= 0f || _dims.TryGetValue(n, out var d) && d[2] >= minHeight)).ToList()
                : new List<string>();
            _filtered[key] = list;
            return list;
        }

        private List<string> Bounded(DecorKind kind, float maxSide)
        {
            if (_bounded.TryGetValue((kind, maxSide), out var cached)) return cached;
            var list = _valid.TryGetValue(kind, out var all)
                ? all.Where(n => _dims.TryGetValue(n, out var d) && d[0] <= maxSide && d[1] <= maxSide).ToList() : new List<string>();
            _bounded[(kind, maxSide)] = list;
            return list;
        }
    }
}
