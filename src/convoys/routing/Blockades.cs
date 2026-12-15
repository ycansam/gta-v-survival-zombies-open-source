using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Convoys
{
    /// <summary>Un tramo de carretera cortado o lento, tal como se escribe en cortes.json.</summary>
    internal sealed class Cut
    {
        public string id { get; set; }
        public string tipo { get; set; }
        public float x { get; set; }
        public float y { get; set; }
        public float r { get; set; }
        /// <summary>Hay un carril libre: se pasa, pero despacio.</summary>
        public bool paso { get; set; }

        internal Vector3 At => new Vector3(x, y, 0f);
    }

    /// <summary>
    /// Todo lo que corta carreteras, conocido de antemano y a kilómetros: sitios fijos del mod, lo que
    /// hay apuntado en decorado.json y lo que los camiones han ido aprendiendo. Da el coste de cada enlace.
    /// </summary>
    internal sealed class Blockades
    {
        private const float Slow = 3f, Closed = 50f, Learned = 15f;
        private const int RefreshMs = 60000, MaxLearned = 200;

        private readonly string _path;
        private readonly Layout _layout;
        private readonly RoadGraph _graph;
        private readonly List<Cut> _learned = new List<Cut>();
        private List<Cut> _all = new List<Cut>();
        private int _seed, _next;
        private string _signature = "";
        private bool _busy, _dirty;
        private volatile float[] _factors;
        private volatile int _version;

        public Blockades(string path, Layout layout, RoadGraph graph)
        {
            _path = path;
            _layout = layout;
            _graph = graph;
        }

        /// <summary>Sube cada vez que cambia el mapa de cortes.</summary>
        public int Version => _version;

        public float[] Factors => _factors;

        public IReadOnlyList<Cut> All => _all;

        public void Load(int seed)
        {
            _seed = seed;
            _learned.Clear();
            _learned.AddRange((WorldFile.Read<Cut>(_path, seed) ?? new List<Cut>()).Where(c => c.tipo == "aprendido"));
            _signature = "";
            _next = 0;
        }

        /// <summary>Un camión no ha podido pasar por aquí.</summary>
        public void Learn(Vector3 at)
        {
            if (_learned.Count >= MaxLearned || _learned.Any(c => c.At.DistanceTo2D(at) < Learned)) return;
            _learned.Add(new Cut { id = $"aprendido{_learned.Count}", tipo = "aprendido", x = at.X, y = at.Y, r = Learned });
            _next = 0;
        }

        /// <summary>Se revisa de vez en cuando; el cálculo pesado va a un hilo aparte.</summary>
        public void Update()
        {
            if (!_graph.Ready || _busy || Game.GameTime < _next) return;
            _next = Game.GameTime + RefreshMs;
            var cuts = Derive().Concat(_learned).ToList();
            string signature = string.Join("|", cuts.Select(c => $"{c.tipo}{(int)c.x},{(int)c.y},{(int)c.r}{c.paso}"));
            if (signature == _signature) return;
            _signature = signature;
            _all = cuts;
            if (_seed != 0) WorldFile.Write(_path, _seed, cuts);
            _busy = true;
            Task.Run(() =>
            {
                try
                {
                    _factors = Compute(cuts);
                    _version++;
                }
                finally
                {
                    _busy = false;
                }
            });
        }

        private float[] Compute(List<Cut> cuts)
        {
            var node = new float[_graph.Nodes];
            for (int i = 0; i < node.Length; i++) node[i] = 1f;
            foreach (var cut in cuts)
            {
                float factor = cut.paso ? Slow : Closed;
                _graph.Within(cut.x, cut.y, cut.r, i => node[i] = Math.Max(node[i], factor));
            }
            var edge = new float[_graph.Edges];
            for (int a = 0; a < node.Length; a++)
                for (int e = _graph.First(a); e < _graph.Last(a); e++) edge[e] = Math.Max(node[a], node[_graph.Target(e)]);
            return edge;
        }

        private IEnumerable<Cut> Derive()
        {
            int n = 0;
            foreach (var p in WorldSettings.Hotspots.Concat(WorldSettings.Roadblocks))
                yield return Make("corte", p, 40f, true, n++);
            foreach (var o in OutpostSettings.All)
                yield return o.Checkpoint ? Make("control", o.Position, 40f, true, n++)
                    : Make(o.Military ? "base" : "campamento", o.Position, o.Military ? 50f : 45f, false, n++);
            foreach (var p in JamSettings.Sites) yield return Make("cola", p, 120f, true, n++);
            foreach (var s in StrongholdSettings.All) yield return Make("fortaleza", s.Center, 70f, false, n++);
            // Lo realmente construido, apuntado en decorado.json.
            foreach (var p in _layout.Spots("muralla")) yield return Make("muralla", p, 30f, false, n++);
            foreach (var p in _layout.Spots("road")) yield return Make("corte", p, 40f, true, n++);
            foreach (var p in _layout.Spots("jam")) yield return Make("cola", p, 120f, true, n++);
        }

        private static Cut Make(string kind, Vector3 at, float radius, bool pass, int n) =>
            new Cut { id = kind + n, tipo = kind, x = at.X, y = at.Y, r = radius, paso = pass };
    }
}
