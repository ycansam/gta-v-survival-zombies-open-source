using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using GTA.Math;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// La red de carreteras de todo el mapa (data/carreteras.txt), cargada en segundo plano. No usa el
    /// juego, así que se puede consultar a kilómetros del jugador.
    /// </summary>
    internal sealed class RoadGraph
    {
        private const float Bucket = 200f, Freeway = 1.3f, Gravel = 2f, Side = 1.15f;
        private const int FreewayFlag = 1, GravelFlag = 2, SideFlag = 4;

        private float[] _x, _y, _z, _cost;
        private int[] _start, _to;
        private byte[] _flags;
        private bool[] _bridge;
        private readonly Dictionary<long, List<int>> _buckets = new Dictionary<long, List<int>>();
        private volatile bool _ready, _failed;

        public bool Ready => _ready;
        /// <summary>Sin el fichero o dañado: no habrá red.</summary>
        public bool Failed => _failed;
        public bool Highway(int node) => (_flags[node] & FreewayFlag) != 0;
        /// <summary>Autopista o tramo corto sin marca entre dos autopistas (hueco de datos): se trata como autopista.</summary>
        public bool HighwayLike(int node) => Highway(node) || _bridge[node];
        /// <summary>Nodos rellenados como puente entre tramos de autopista.</summary>
        public int Bridged { get; private set; }
        /// <summary>Camino de campo: de tierra o secundario.</summary>
        public bool Track(int node) => (_flags[node] & (GravelFlag | SideFlag)) != 0;
        public int Nodes => _x == null ? 0 : _x.Length;
        public int Edges => _to == null ? 0 : _to.Length;

        public static RoadGraph Start(string path)
        {
            var graph = new RoadGraph();
            Task.Run(() => graph.Load(path));
            return graph;
        }

        public Vector3 At(int node) => new Vector3(_x[node], _y[node], _z[node]);

        public int First(int node) => _start[node];
        public int Last(int node) => _start[node + 1];
        public int Target(int edge) => _to[edge];
        public float Cost(int edge) => _cost[edge];

        /// <summary>El nodo más cercano; −1 si no hay red cargada o no hay ninguno a menos de 1 km.</summary>
        public int Nearest(Vector3 point)
        {
            if (!_ready) return -1;
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int ring = 0; ring <= 5; ring++)
            {
                Within(point.X, point.Y, ring * Bucket + Bucket, node =>
                {
                    float dx = _x[node] - point.X, dy = _y[node] - point.Y, dz = (_z[node] - point.Z) * 0.5f;
                    float d = dx * dx + dy * dy + dz * dz;
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        best = node;
                    }
                });
                if (best >= 0) return best;
            }
            return best;
        }

        /// <summary>
        /// El nodo de la carretera por la que va, en su sentido: cerca, a su altura y con alguna calle que siga su rumbo;
        /// delante mejor que detrás. Sin ninguno, el más cercano.
        /// </summary>
        public int NearestAhead(Vector3 point, Vector3 heading, float radius = 40f)
        {
            if (!_ready) return -1;
            var dir = new Vector3(heading.X, heading.Y, 0f);
            if (dir.LengthSquared() < 0.01f) return Nearest(point);
            dir.Normalize();
            int best = -1;
            float bestScore = float.MaxValue;
            Within(point.X, point.Y, radius, node =>
            {
                if (Math.Abs(_z[node] - point.Z) > 3f) return;
                bool along = false;
                var origin = At(node);
                for (int e = First(node); e < Last(node) && !along; e++)
                {
                    var edge = At(Target(e)) - origin;
                    edge.Z = 0f;
                    if (edge.LengthSquared() > 0.01f && Math.Abs(Vector3.Dot(Vector3.Normalize(edge), dir)) > 0.7f) along = true;
                }
                if (!along) return;
                float dx = _x[node] - point.X, dy = _y[node] - point.Y;
                float ahead = dx * dir.X + dy * dir.Y, side = Math.Abs(-dx * dir.Y + dy * dir.X);
                float score = side + Math.Max(0f, -ahead) * 1f + Math.Max(0f, 4f - ahead) * 0.2f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = node;
                }
            });
            return best >= 0 ? best : Nearest(point);
        }

        /// <summary>Recorre los nodos a menos de r metros (en planta) de un punto.</summary>
        public void Within(float x, float y, float r, Action<int> visit)
        {
            int x0 = (int)Math.Floor((x - r) / Bucket), x1 = (int)Math.Floor((x + r) / Bucket);
            int y0 = (int)Math.Floor((y - r) / Bucket), y1 = (int)Math.Floor((y + r) / Bucket);
            float limit = r * r;
            for (int bx = x0; bx <= x1; bx++)
                for (int by = y0; by <= y1; by++)
                    if (_buckets.TryGetValue(Key(bx, by), out var list))
                        foreach (int node in list)
                        {
                            float dx = _x[node] - x, dy = _y[node] - y;
                            if (dx * dx + dy * dy <= limit) visit(node);
                        }
        }

        /// <summary>
        /// Huecos sin marca entre autopistas: desde cada arista que sale de una autopista a un nodo sin marca se sigue la calle más recta
        /// (giro máximo 35 grados, 350 m, 60 pasos, 8 m de desnivel); si llega a otra autopista, los nodos recorridos se marcan.
        /// </summary>
        private bool[] FindBridges(int n)
        {
            var bridge = new bool[n];
            const int Skip = GravelFlag | SideFlag;
            var path = new List<int>();
            for (int a = 0; a < n; a++)
            {
                if ((_flags[a] & FreewayFlag) == 0) continue;
                for (int k = _start[a]; k < _start[a + 1]; k++)
                {
                    int first = _to[k];
                    if ((_flags[first] & (FreewayFlag | Skip)) != 0) continue;
                    path.Clear();
                    int prev = a, cur = first;
                    float dirX = _x[first] - _x[a], dirY = _y[first] - _y[a], length = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
                    if (length < 0.1f) continue;
                    dirX /= length; dirY /= length;
                    float travelled = length;
                    bool found = false;
                    for (int step = 0; step < 60; step++)
                    {
                        if (Math.Abs(_z[cur] - _z[a]) > 8f || travelled > 350f) break;
                        path.Add(cur);
                        int best = -1;
                        float bestDot = -2f, bx = 0f, by = 0f, bl = 0f;
                        for (int e = _start[cur]; e < _start[cur + 1]; e++)
                        {
                            int next = _to[e];
                            if (next == prev || (_flags[next] & Skip) != 0) continue;
                            float dx = _x[next] - _x[cur], dy = _y[next] - _y[cur], l = (float)Math.Sqrt(dx * dx + dy * dy);
                            if (l < 0.1f) continue;
                            float dot = (dx * dirX + dy * dirY) / l;
                            if (dot > bestDot) { bestDot = dot; best = next; bx = dx / l; by = dy / l; bl = l; }
                        }
                        if (best < 0 || bestDot < 0.8192f) break; // cos 35 grados
                        if ((_flags[best] & FreewayFlag) != 0) { found = best != a; break; }
                        prev = cur; cur = best; dirX = bx; dirY = by; travelled += bl;
                    }
                    if (!found) continue;
                    foreach (int node in path)
                        if (!bridge[node]) { bridge[node] = true; Bridged++; }
                }
            }
            return bridge;
        }

        private static long Key(int bx, int by) => ((long)bx << 32) ^ (uint)by;

        private void Load(string path)
        {
            try
            {
                var lines = File.ReadAllLines(path);
                int n = int.Parse(lines[0], CultureInfo.InvariantCulture);
                var x = new float[n];
                var y = new float[n];
                var z = new float[n];
                var flags = new byte[n];
                for (int i = 0; i < n; i++)
                {
                    var p = lines[i + 1].Split(';');
                    x[i] = float.Parse(p[0], CultureInfo.InvariantCulture);
                    y[i] = float.Parse(p[1], CultureInfo.InvariantCulture);
                    z[i] = float.Parse(p[2], CultureInfo.InvariantCulture);
                    flags[i] = byte.Parse(p[3], CultureInfo.InvariantCulture);
                }
                int e = int.Parse(lines[n + 1], CultureInfo.InvariantCulture);
                var from = new int[e];
                var to = new int[e];
                var start = new int[n + 1];
                for (int i = 0; i < e; i++)
                {
                    var p = lines[n + 2 + i].Split(';');
                    from[i] = int.Parse(p[0], CultureInfo.InvariantCulture);
                    to[i] = int.Parse(p[1], CultureInfo.InvariantCulture);
                    start[from[i] + 1]++;
                }
                for (int i = 0; i < n; i++) start[i + 1] += start[i];
                var fill = (int[])start.Clone();
                var sorted = new int[e];
                for (int i = 0; i < e; i++) sorted[fill[from[i]]++] = to[i];
                var cost = new float[e];
                for (int a = 0; a < n; a++)
                    for (int k = start[a]; k < start[a + 1]; k++)
                    {
                        int b = sorted[k];
                        float dx = x[b] - x[a], dy = y[b] - y[a];
                        float length = (float)Math.Sqrt(dx * dx + dy * dy);
                        int f = flags[b];
                        cost[k] = length * ((f & GravelFlag) != 0 ? Gravel : (f & FreewayFlag) != 0 ? Freeway : (f & SideFlag) != 0 ? Side : 1f);
                    }
                _x = x; _y = y; _z = z; _flags = flags; _start = start; _to = sorted; _cost = cost;
                _bridge = FindBridges(n);
                for (int i = 0; i < n; i++)
                {
                    long key = Key((int)Math.Floor(x[i] / Bucket), (int)Math.Floor(y[i] / Bucket));
                    if (!_buckets.TryGetValue(key, out var list)) _buckets[key] = list = new List<int>();
                    list.Add(i);
                }
                _ready = true;
            }
            catch (Exception)
            {
                _failed = true;
                // Sin el fichero o dañado no hay GPS: los camiones siguen en línea recta como antes.
            }
        }
    }
}
