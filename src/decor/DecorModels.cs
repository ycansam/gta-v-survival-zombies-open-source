using System;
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
        private readonly Dictionary<DecorKind, List<string>> _small = new Dictionary<DecorKind, List<string>>();
        private readonly Dictionary<(DecorKind, Biome), List<string>> _source = new Dictionary<(DecorKind, Biome), List<string>>();
        private readonly Dictionary<(int, DecorKind, Biome, float, string), List<string>> _derived = new Dictionary<(int, DecorKind, Biome, float, string), List<string>>();
        private readonly List<string> _rejected = new List<string>();

        public DecorModels(string path) => _path = path;

        public bool Ready { get; private set; }

        public bool FileExists => File.Exists(_path);

        /// <summary>Lee el fichero; sin él no hay modelos y hay que verificarlos.</summary>
        public void Load()
        {
            _valid.Clear();
            _dims.Clear();
            _small.Clear();
            _source.Clear();
            _derived.Clear();
            _rejected.Clear();
            Ready = false;
            if (!File.Exists(_path)) return;
            var lines = File.ReadAllLines(_path);
            // Un catálogo distinto al de ahora: el fichero está obsoleto y se vuelven a verificar los candidatos.
            if (!lines.Contains("# catalogo;" + DecorCatalog.Version)) return;
            foreach (var line in lines)
            {
                if (line.StartsWith("#descartado;")) { _rejected.Add(line.Substring(12)); continue; }
                if (line.StartsWith("#") || line.Trim().Length == 0) continue;
                var p = line.Split(';');
                if (p.Length < 2 || !System.Enum.TryParse(p[0], out DecorKind kind) || DecorBan.Is(p[1])) continue;
                if (!_valid.TryGetValue(kind, out var list)) _valid[kind] = list = new List<string>();
                list.Add(p[1]);
                Classify(kind, p);
            }
            Ready = true;
            ModelReport.Trace(_valid, _rejected);
        }

        private void Classify(DecorKind kind, string[] p)
        {
            if (p.Length < 5) return;
            var c = System.Globalization.CultureInfo.InvariantCulture;
            if (!float.TryParse(p[2], System.Globalization.NumberStyles.Float, c, out float w) || !float.TryParse(p[3], System.Globalization.NumberStyles.Float, c, out float d)
                || !float.TryParse(p[4], System.Globalization.NumberStyles.Float, c, out float h)) return;
            _dims[p[1]] = new[] { w, d, h };
            // Todo lo que no es vegetación ni roca es dinámico: se mueve al chocar (vallas, contenedores, cajas, basura, bloques de obra).
            bool dynamicKind = kind == DecorKind.Litter || kind == DecorKind.Bag || kind == DecorKind.Bin || kind == DecorKind.Pile || kind == DecorKind.Fence
                || kind == DecorKind.Block && !p[1].StartsWith("prop_rock_") && p[1] != "prop_pipes_conc_01";
            if (dynamicKind) Add(_small, kind, p[1]);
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

        /// <summary>El modelo número pick (módulo los válidos que encajan en el bioma); nulo si no hay ninguno de ese tipo. maxSide acota ancho y fondo.</summary>
        public string Pick(DecorKind kind, int pick, bool lowOnly = false, float maxSide = 0f, float minHeight = 0f, string prefix = null, bool meadow = false, Biome biome = Biome.None)
        {
            var src = Source(kind, Biome.None);
            if (src.Count == 0) return null;
            var local = Source(kind, biome);
            var special = meadow && kind == DecorKind.Grass ? Large(kind, biome, local) : minHeight > 0f || !string.IsNullOrEmpty(prefix) ? Filtered(kind, biome, local, minHeight, prefix) : null;
            if (special != null && special.Count > 0) return special[(pick & int.MaxValue) % special.Count];
            var list = maxSide > 0f ? Bounded(kind, biome, local, maxSide) : lowOnly ? Low(kind, biome, local) : local;
            if (list.Count == 0 && biome != Biome.None) return Pick(kind, pick, lowOnly, maxSide, minHeight, prefix, meadow);
            return list.Count > 0 ? list[(pick & int.MaxValue) % list.Count] : null;
        }

        public bool Has(DecorKind kind) => _valid.TryGetValue(kind, out var list) && list.Count > 0;

        /// <summary>Los válidos del tipo que encajan en el bioma (todos si ninguno encaja o el bioma es None).</summary>
        private List<string> Source(DecorKind kind, Biome biome)
        {
            if (_source.TryGetValue((kind, biome), out var cached)) return cached;
            List<string> list;
            if (!_valid.TryGetValue(kind, out var all)) list = new List<string>();
            else if (biome == Biome.None) list = all;
            else
            {
                list = all.Where(n => (BiomeTags.For(n) & biome) != 0).ToList();
                if (list.Count == 0) list = all;
            }
            _source[(kind, biome)] = list;
            return list;
        }

        private List<string> Derive(int tag, DecorKind kind, Biome biome, float number, string text, Func<List<string>> make)
        {
            var key = (tag, kind, biome, number, text ?? "");
            if (!_derived.TryGetValue(key, out var list)) _derived[key] = list = make();
            return list;
        }

        /// <summary>Las 5 mayores (ancho x fondo) de alto hasta 1,6 m: cubren más superficie con menos piezas.</summary>
        private List<string> Large(DecorKind kind, Biome biome, List<string> src) => Derive(0, kind, biome, 0f, null, () =>
            src.Where(n => _dims.TryGetValue(n, out var d) && d[2] <= 1.6f).OrderByDescending(n => _dims[n][0] * _dims[n][1]).Take(5).ToList());

        private List<string> Low(DecorKind kind, Biome biome, List<string> src) => Derive(1, kind, biome, 0f, null, () =>
            src.Where(n => _dims.TryGetValue(n, out var d) && d[2] <= 1.5f).ToList());

        private List<string> Filtered(DecorKind kind, Biome biome, List<string> src, float minHeight, string prefix) => Derive(2, kind, biome, minHeight, prefix, () =>
            src.Where(n => (string.IsNullOrEmpty(prefix) || n.StartsWith(prefix)) && (minHeight <= 0f || _dims.TryGetValue(n, out var d) && d[2] >= minHeight)).ToList());

        private List<string> Bounded(DecorKind kind, Biome biome, List<string> src, float maxSide) => Derive(3, kind, biome, maxSide, null, () =>
            src.Where(n => _dims.TryGetValue(n, out var d) && d[0] <= maxSide && d[1] <= maxSide).ToList());
    }
}
