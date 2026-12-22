using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using CodeWalker.GameFiles;

namespace MapPack
{
    /// <summary>Exporta a luces.txt las posiciones de farolas, semáforos y luces de pared exteriores de los ymap activos (modelo|x|y|z).</summary>
    internal static class Lights
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // Debe coincidir con src\lighting\LampModels.cs.
        private static readonly string[] Street = { "prop_streetlight_01", "prop_streetlight_01b", "prop_streetlight_03c", "prop_streetlight_03d", "prop_streetlight_05",
            "prop_streetlight_07a", "prop_streetlight_07b", "prop_streetlight_08", "prop_streetlight_11a", "prop_streetlight_11b", "prop_streetlight_11c",
            "prop_streetlight_14a", "prop_chall_lamp_02" };
        private static readonly string[] Signal = { "prop_traffic_01a", "prop_traffic_01b", "prop_traffic_01d", "prop_traffic_03b" };
        private static readonly string[] Wall = { "prop_wall_light_01a", "prop_wall_light_02a", "prop_wall_light_03a", "prop_wall_light_04a", "prop_wall_light_05a",
            "prop_wall_light_05c", "prop_wall_light_06a", "prop_wall_light_07a", "prop_wall_light_08a", "prop_wall_light_09a", "prop_wall_light_09c",
            "prop_wall_light_11", "prop_wall_light_12a", "prop_wall_light_13a", "prop_wall_light_14a", "prop_wall_light_16c", "prop_wall_light_16e",
            "prop_wall_light_17a", "prop_wall_light_17b" };

        private const int MaxTotal = 40000;

        public static int Run(string game, string outFile)
        {
            GameFileCache gfc;
            try { gfc = Sweep.Open(game, true); }
            catch (Exception e) { Console.Error.WriteLine("EnableMods=true falló (" + e.Message + "); reintento sin mods"); gfc = Sweep.Open(game, false); }
            var names = new Dictionary<uint, string>();
            foreach (var n in Street.Concat(Signal).Concat(Wall)) names[JenkHash.GenHash(n)] = n;
            var found = Collect(gfc, names);
            if (found.Count > MaxTotal)
            {
                Console.WriteLine($"{found.Count} lámparas > {MaxTotal}: solo farolas y semáforos");
                found = found.Where(l => !l.Model.StartsWith("prop_wall_light")).ToList();
            }
            found = found.OrderBy(l => l.Model, StringComparer.Ordinal).ThenBy(l => l.X).ThenBy(l => l.Y).ThenBy(l => l.Z).ToList();
            var sb = new StringBuilder();
            foreach (var l in found) sb.Append(l.Model).Append('|').Append(l.X.ToString("0.##", Inv)).Append('|').Append(l.Y.ToString("0.##", Inv)).Append('|').Append(l.Z.ToString("0.##", Inv)).Append('\n');
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outFile)));
            File.WriteAllText(outFile, sb.ToString(), new UTF8Encoding(false));
            Console.WriteLine($"{found.Count} lámparas -> {outFile} ({new FileInfo(outFile).Length} bytes)");
            foreach (var g in found.GroupBy(l => Street.Contains(l.Model) ? "calle" : Signal.Contains(l.Model) ? "semaforo" : "pared")) Console.WriteLine($"  {g.Key}: {g.Count()}");
            foreach (var g in found.GroupBy(l => l.Model).OrderByDescending(g => g.Count())) Console.WriteLine($"    {g.Key}: {g.Count()}");
            return 0;
        }

        private struct Lamp { public string Model; public float X, Y, Z; }

        private static List<Lamp> Collect(GameFileCache gfc, Dictionary<uint, string> names)
        {
            var list = new List<Lamp>();
            // Celdas de 1 m para descartar duplicados a menos de 1 m (mismo modelo en ymaps solapados).
            var grid = new Dictionary<(int, int), List<int>>();
            int ok = 0, fail = 0;
            foreach (var kv in gfc.YmapDict.ToList())
            {
                YmapFile y;
                try { y = gfc.RpfMan.GetFile<YmapFile>(kv.Value); } catch { fail++; continue; }
                if (y == null || y.AllEntities == null) { fail++; continue; }
                ok++;
                foreach (var e in y.AllEntities)
                {
                    var c = e._CEntityDef;
                    if (!names.TryGetValue(c.archetypeName.Hash, out var model)) continue;
                    float x = c.position.X, yy = c.position.Y, z = c.position.Z;
                    int gx = (int)Math.Floor(x), gy = (int)Math.Floor(yy);
                    bool dup = false;
                    for (int dx = -1; dx <= 1 && !dup; dx++)
                        for (int dy = -1; dy <= 1 && !dup; dy++)
                            if (grid.TryGetValue((gx + dx, gy + dy), out var ids))
                                foreach (int i in ids)
                                {
                                    var o = list[i];
                                    if ((o.X - x) * (o.X - x) + (o.Y - yy) * (o.Y - yy) + (o.Z - z) * (o.Z - z) < 1f) { dup = true; break; }
                                }
                    if (dup) continue;
                    if (!grid.TryGetValue((gx, gy), out var cell)) grid[(gx, gy)] = cell = new List<int>();
                    cell.Add(list.Count);
                    list.Add(new Lamp { Model = model, X = x, Y = yy, Z = z });
                }
            }
            Console.WriteLine($"ymap leídos={ok} fallidos={fail}");
            return list;
        }
    }
}
