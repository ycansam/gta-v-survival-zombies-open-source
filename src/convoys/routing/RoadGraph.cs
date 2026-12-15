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
        private const float Bucket = 200f, Freeway = 0.8f, Gravel = 2.5f, Side = 1.2f;
        private const int FreewayFlag = 1, GravelFlag = 2, SideFlag = 4;

        private float[] _x, _y, _z, _cost;
        private int[] _start, _to;
        private readonly Dictionary<long, List<int>> _buckets = new Dictionary<long, List<int>>();
        private volatile bool _ready;

        public bool Ready => _ready;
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
                _x = x; _y = y; _z = z; _start = start; _to = sorted; _cost = cost;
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
                // Sin el fichero o dañado no hay GPS: los camiones siguen en línea recta como antes.
            }
        }
    }
}
