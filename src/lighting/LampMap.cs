using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using GTA.Math;
using UltimoRefugio.Config;

namespace UltimoRefugio.Lighting
{
    /// <summary>
    /// Posiciones de lámparas exteriores sacadas offline del mapa (data\luces.txt, herramienta mappack «luces»), indexadas en celdas.
    /// Se cargan una vez en un hilo aparte; la consulta por radio rellena una lista reutilizable sin asignar memoria.
    /// </summary>
    internal sealed class LampMap
    {
        private readonly string _path;
        private volatile int _state; // 0 sin cargar, 1 cargando, 2 lista, 3 fallida
        private float[] _x, _y, _z;
        private LampKind[] _kind;
        private Dictionary<long, int[]> _cells;

        public LampMap(string folder) { _path = Path.Combine(folder, LightingSettings.MapFile); }

        public bool Ready => _state == 2;
        public int Count => _x == null ? 0 : _x.Length;
        public Vector3 PositionOf(int i) { return new Vector3(_x[i], _y[i], _z[i]); }
        public LampKind KindOf(int i) { return _kind[i]; }

        /// <summary>Lanza la carga en segundo plano la primera vez; no bloquea el fotograma.</summary>
        public void EnsureLoading()
        {
            if (_state != 0) return;
            _state = 1;
            ThreadPool.QueueUserWorkItem(_ => Load());
        }

        private static long Key(int cx, int cy) { return ((long)cx << 32) ^ (uint)cy; }

        private void Load()
        {
            try
            {
                if (!File.Exists(_path)) { _state = 3; return; }
                var lines = File.ReadAllLines(_path);
                var x = new float[lines.Length]; var y = new float[lines.Length]; var z = new float[lines.Length]; var kind = new LampKind[lines.Length];
                var lists = new Dictionary<long, List<int>>();
                int n = 0;
                foreach (string line in lines)
                {
                    string[] c = line.Split('|');
                    if (c.Length < 4) continue;
                    float px, py, pz;
                    if (!float.TryParse(c[1], NumberStyles.Float, CultureInfo.InvariantCulture, out px) || !float.TryParse(c[2], NumberStyles.Float, CultureInfo.InvariantCulture, out py)
                        || !float.TryParse(c[3], NumberStyles.Float, CultureInfo.InvariantCulture, out pz)) continue;
                    x[n] = px; y[n] = py; z[n] = pz;
                    kind[n] = c[0].StartsWith("prop_traffic") ? LampKind.Signal : c[0].StartsWith("prop_wall_light") ? LampKind.Wall : LampKind.Street;
                    long k = Key((int)Math.Floor(px / LightingSettings.MapCell), (int)Math.Floor(py / LightingSettings.MapCell));
                    List<int> l;
                    if (!lists.TryGetValue(k, out l)) lists[k] = l = new List<int>();
                    l.Add(n);
                    n++;
                }
                var cells = new Dictionary<long, int[]>(lists.Count);
                foreach (var kv in lists) cells[kv.Key] = kv.Value.ToArray();
                Array.Resize(ref x, n); Array.Resize(ref y, n); Array.Resize(ref z, n); Array.Resize(ref kind, n);
                _x = x; _y = y; _z = z; _kind = kind; _cells = cells;
                _state = 2;
            }
            catch (Exception) { _state = 3; }
        }

        /// <summary>Rellena result con los índices de lámparas a menos de radius metros (2D) de at.</summary>
        public void Query(Vector3 at, float radius, List<int> result)
        {
            result.Clear();
            if (_state != 2) return;
            float r2 = radius * radius;
            int x0 = (int)Math.Floor((at.X - radius) / LightingSettings.MapCell), x1 = (int)Math.Floor((at.X + radius) / LightingSettings.MapCell);
            int y0 = (int)Math.Floor((at.Y - radius) / LightingSettings.MapCell), y1 = (int)Math.Floor((at.Y + radius) / LightingSettings.MapCell);
            for (int cx = x0; cx <= x1; cx++)
                for (int cy = y0; cy <= y1; cy++)
                {
                    int[] ids;
                    if (!_cells.TryGetValue(Key(cx, cy), out ids)) continue;
                    for (int i = 0; i < ids.Length; i++)
                    {
                        int id = ids[i];
                        float dx = _x[id] - at.X, dy = _y[id] - at.Y;
                        if (dx * dx + dy * dy <= r2) result.Add(id);
                    }
                }
        }
    }
}
