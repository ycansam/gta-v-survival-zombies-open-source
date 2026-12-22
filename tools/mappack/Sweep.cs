using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using CodeWalker.GameFiles;

namespace MapPack
{
    /// <summary>Barrido del entorno: conteo de modelos por tipo dentro de un círculo (around) o por celdas de todo el mapa (celdas).</summary>
    internal static class Sweep
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly string[] Types = { "vegetacion", "cesped_parque", "valla", "senal", "basura", "roca", "mobiliario", "otros" };
        private static readonly string[] Key = { "vegetacion", "cesped_parque", "valla", "senal", "mobiliario" };

        public static string Classify(string n)
        {
            if (Has(n, "parknmeter", "parkingmeter")) return "mobiliario";
            if (Has(n, "lawn", "grass", "turf", "golf", "park") && !Has(n, "carpark", "car_park") && !n.StartsWith("prop_grass") && !n.StartsWith("prop_veg")) return "cesped_parque";
            if (n.StartsWith("prop_bush") || n.StartsWith("prop_tree") || n.StartsWith("prop_palm") || n.StartsWith("prop_grass") || n.StartsWith("prop_veg") ||
                n.StartsWith("prop_plant") || n.StartsWith("prop_fern") || n.StartsWith("prop_cactus") || n.StartsWith("prop_joshua") || n.StartsWith("proc_") ||
                n.StartsWith("h4_prop_bush") || n.StartsWith("h4_prop_tree")) return "vegetacion";
            if (Has(n, "fnc", "fence", "barrier", "rail") || n.StartsWith("wall_")) return "valla";
            if (Has(n, "sign", "street", "traffic", "lamp", "light_post", "lightpost")) return "senal";
            if (Has(n, "bin", "dump", "skip", "rub_", "litter", "binbag")) return "basura";
            if (Has(n, "rock")) return "roca";
            if (Has(n, "bench", "table", "chair", "bbq", "parkingmeter", "hydrant", "phonebox")) return "mobiliario";
            return "otros";
        }

        private static bool Has(string n, params string[] k) { foreach (var s in k) if (n.Contains(s)) return true; return false; }

        internal static GameFileCache Open(string game, bool mods = false)
        {
            GTA5Keys.LoadFromPath(game);
            var gfc = new GameFileCache(2147483648, 10, game, false, "", mods, "");
            gfc.LoadVehicles = false; gfc.LoadPeds = false; gfc.LoadAudio = false;
            gfc.EnableDlc = true;
            gfc.Init(s => { }, s => Console.Error.WriteLine(s));
            return gfc;
        }

        internal static string NameOf(uint h, Dictionary<uint, string> extra)
        {
            if (extra.TryGetValue(h, out var n)) return n;
            var s = JenkIndex.TryGetString(h);
            return string.IsNullOrEmpty(s) ? "hash_" + h.ToString("x8") : s.ToLowerInvariant();
        }

        private static Dictionary<uint, string> ExtraNames()
        {
            var d = new Dictionary<uint, string>();
            string f = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "modelos-decorado.txt");
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f)) { var t = l.Trim().ToLowerInvariant(); if (t.Length > 0 && !t.StartsWith("#")) d[JenkHash.GenHash(t)] = t; }
            return d;
        }

        /// <summary>Recorre todos los ymap activos; cb(modelo, x, y, z).</summary>
        private static void Walk(GameFileCache gfc, Action<string, float, float, float> cb, Func<YmapFile, bool> filter)
        {
            var extra = ExtraNames();
            int ok = 0, fail = 0, ents = 0;
            var cache = new Dictionary<uint, string>();
            foreach (var kv in gfc.YmapDict.ToList())
            {
                YmapFile y;
                try { y = gfc.RpfMan.GetFile<YmapFile>(kv.Value); } catch { fail++; continue; }
                if (y == null || y.CMapData.name == 0 && y.AllEntities == null) { fail++; continue; }
                ok++;
                if (y.AllEntities == null || (filter != null && !filter(y))) continue;
                foreach (var e in y.AllEntities)
                {
                    var c = e._CEntityDef;
                    uint h = c.archetypeName.Hash;
                    if (!cache.TryGetValue(h, out var n)) cache[h] = n = NameOf(h, extra);
                    cb(n, c.position.X, c.position.Y, c.position.Z);
                    ents++;
                }
            }
            Console.WriteLine($"ymap leídos={ok} fallidos/ilegibles={fail} entidades recorridas={ents}");
        }

        public static int Around(string game, float x, float y, float r, string output)
        {
            var gfc = Open(game);
            var acc = new Dictionary<string, Acc>();
            Walk(gfc, (n, ex, ey, ez) =>
            {
                float dx = ex - x, dy = ey - y, d2 = dx * dx + dy * dy;
                if (d2 > r * r) return;
                if (!acc.TryGetValue(n, out var a)) acc[n] = a = new Acc { X = ex, Y = ey, Z = ez };
                a.Count++; double d = Math.Sqrt(d2); a.Sum += d; if (d < a.Min) a.Min = d;
            }, ym =>
            {
                var m = ym.CMapData;
                float mg = r + 50f;
                bool ext = m.streamingExtentsMax.X > m.streamingExtentsMin.X || m.entitiesExtentsMax.X > m.entitiesExtentsMin.X;
                if (!ext) return true;
                var mn = m.entitiesExtentsMax.X > m.entitiesExtentsMin.X ? m.entitiesExtentsMin : m.streamingExtentsMin;
                var mx = m.entitiesExtentsMax.X > m.entitiesExtentsMin.X ? m.entitiesExtentsMax : m.streamingExtentsMax;
                return x + mg >= mn.X && x - mg <= mx.X && y + mg >= mn.Y && y - mg <= mx.Y;
            });
            var sb = new StringBuilder("modelo;cuenta;distMin;distMedia;ejemploX;ejemploY;ejemploZ;tipo\n");
            foreach (var kv in acc.OrderByDescending(k => k.Value.Count))
            {
                var a = kv.Value;
                sb.AppendLine(string.Join(";", kv.Key, a.Count, a.Min.ToString("F1", Inv), (a.Sum / a.Count).ToString("F1", Inv),
                    a.X.ToString("F1", Inv), a.Y.ToString("F1", Inv), a.Z.ToString("F1", Inv), Classify(kv.Key)));
            }
            File.WriteAllText(output, sb.ToString());
            Console.WriteLine($"{acc.Count} modelos distintos en radio {r} de ({x},{y}) -> {output}");
            foreach (var t in Types)
            {
                var m = acc.Where(k => Classify(k.Key) == t).OrderByDescending(k => k.Value.Count).ToList();
                Console.WriteLine($"== {t}: {m.Sum(k => k.Value.Count)} entidades, {m.Count} modelos");
                foreach (var k in m.Take(15)) Console.WriteLine($"   {k.Key} x{k.Value.Count}");
            }
            return 0;
        }

        public static int Celdas(string game, float size, string output)
        {
            var gfc = Open(game);
            var byType = new Dictionary<(int, int, string), int>();
            var byModel = new Dictionary<(int, int, string), int>();
            Walk(gfc, (n, ex, ey, ez) =>
            {
                int cx = (int)Math.Floor(ex / size), cy = (int)Math.Floor(ey / size);
                string t = Classify(n);
                byType[(cx, cy, t)] = byType.TryGetValue((cx, cy, t), out var c) ? c + 1 : 1;
                if (Key.Contains(t)) byModel[(cx, cy, n)] = byModel.TryGetValue((cx, cy, n), out var m) ? m + 1 : 1;
            }, null);
            var sb = new StringBuilder("cx;cy;tipo;cuenta\n");
            foreach (var k in byType.OrderBy(k => k.Key.Item1).ThenBy(k => k.Key.Item2).ThenBy(k => k.Key.Item3))
                sb.AppendLine($"{k.Key.Item1};{k.Key.Item2};{k.Key.Item3};{k.Value}");
            sb.AppendLine();
            sb.AppendLine("cx;cy;modelo;cuenta");
            foreach (var g in byModel.GroupBy(k => (k.Key.Item1, k.Key.Item2)).OrderBy(g => g.Key.Item1).ThenBy(g => g.Key.Item2))
                foreach (var k in g.OrderByDescending(k => k.Value).Take(10)) sb.AppendLine($"{k.Key.Item1};{k.Key.Item2};{k.Key.Item3};{k.Value}");
            File.WriteAllText(output, sb.ToString());
            Console.WriteLine($"{byType.Count} filas celda/tipo -> {output} (celda {size} m)");
            return 0;
        }

        private sealed class Acc { public int Count; public double Sum, Min = double.MaxValue; public float X, Y, Z; }
    }
}
