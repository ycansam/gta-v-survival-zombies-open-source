using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using CodeWalker.GameFiles;

namespace MapPack
{
    /// <summary>Registro offline de todos los MLO: tipos, habitaciones, puntos de mobiliario e instancias; y su informe de cobertura.</summary>
    internal static class Interiors
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly string[] PointClasses = { "mesa", "estante", "armario", "caja" };

        private sealed class Inst { public uint Hash; public string Ymap, Origen; public float X, Y, Z; public int Activo, Script; }
        private sealed class TypeInfo
        {
            public uint Hash; public string Name, Tipo, Regla; public int Rooms, Ents; public bool SinYtyp;
            public List<string> R = new List<string>(), P = new List<string>();
        }

        private static string F(float v) => v.ToString("0.##", Inv);
        private static string V(float x, float y, float z) => F(x) + ";" + F(y) + ";" + F(z);

        public static int Run(string game, string outDir)
        {
            GameFileCache gfc;
            try { gfc = Sweep.Open(game, true); }
            catch (Exception e) { Console.Error.WriteLine("EnableMods=true falló (" + e.Message + "); reintento sin mods"); gfc = Sweep.Open(game, false); }
            Directory.CreateDirectory(outDir);
            var extra = new Dictionary<uint, string>();
            var insts = new List<Inst>();
            var types = new Dictionary<uint, TypeInfo>();
            var bad = new List<string>();
            var seen = new HashSet<uint>();
            var order = new List<(uint, RpfFileEntry, int)>();
            foreach (var kv in gfc.YmapDict) { order.Add((kv.Key, kv.Value, 1)); seen.Add(kv.Key); }
            foreach (var kv in gfc.AllYmapsDict) if (!seen.Contains(kv.Key)) order.Add((kv.Key, kv.Value, 0));
            int read = 0;
            foreach (var (_, entry, activo) in order)
            {
                try
                {
                    var y = gfc.RpfMan.GetFile<YmapFile>(entry);
                    if (y == null) { bad.Add(entry?.Path ?? "?"); continue; }
                    read++;
                    if (y.MloEntities == null) continue;
                    string ymapName = Path.GetFileNameWithoutExtension(entry.Name).ToLowerInvariant();
                    int script = (int)(y.CMapData.flags & 1);
                    foreach (var e in y.MloEntities)
                    {
                        var c = e._CEntityDef; uint h = c.archetypeName.Hash;
                        var p = c.position;
                        if (insts.Any(i => i.Hash == h && Math.Abs(i.X - p.X) < 1f && Math.Abs(i.Y - p.Y) < 1f && Math.Abs(i.Z - p.Z) < 1f &&
                            (i.X - p.X) * (i.X - p.X) + (i.Y - p.Y) * (i.Y - p.Y) + (i.Z - p.Z) * (i.Z - p.Z) < 1f)) continue;
                        insts.Add(new Inst { Hash = h, Ymap = ymapName, X = p.X, Y = p.Y, Z = p.Z, Activo = activo, Script = script, Origen = entry.Path });
                        if (!types.ContainsKey(h)) types[h] = BuildType(gfc, h, ymapName, extra);
                    }
                }
                catch { bad.Add(entry?.Path ?? "?"); }
            }

            var sb = new StringBuilder();
            foreach (var t in types.Values.OrderBy(t => t.Hash))
            {
                sb.AppendLine(string.Join("|", "T", t.Hash, t.Name, t.Tipo, t.Regla, t.Rooms, t.Ents));
                foreach (var l in t.R) sb.AppendLine(l);
                foreach (var l in t.P) sb.AppendLine(l);
            }
            foreach (var i in insts.OrderBy(i => i.Hash).ThenBy(i => i.Ymap, StringComparer.Ordinal).ThenBy(i => i.X).ThenBy(i => i.Y).ThenBy(i => i.Z))
                sb.AppendLine(string.Join("|", "I", i.Hash, i.Ymap, V(i.X, i.Y, i.Z), i.Activo, i.Script, i.Origen));
            File.WriteAllText(Path.Combine(outDir, "mlo.txt"), sb.ToString(), new UTF8Encoding(false));

            WriteCoverage(outDir, insts, types, bad, read);
            Console.WriteLine($"{insts.Count} instancias, {types.Count} tipos, {bad.Count} ymap ilegibles -> {outDir}");
            return 0;
        }

        private static TypeInfo BuildType(GameFileCache gfc, uint h, string ymapName, Dictionary<uint, string> extra)
        {
            var t = new TypeInfo { Hash = h, Name = Sweep.NameOf(h, extra) };
            var arch = gfc.GetArchetype(h) as MloArchetype;
            if (arch == null) { t.SinYtyp = true; (t.Tipo, t.Regla) = InteriorRules.Classify(t.Name, ymapName, null); return t; }
            var rooms = arch.rooms ?? new MCMloRoomDef[0];
            var ents = arch.entities ?? new MCEntityDef[0];
            t.Rooms = rooms.Length;
            var names = new Dictionary<uint, string>();
            string ModelOf(uint mh) { if (!names.TryGetValue(mh, out var n)) names[mh] = n = Sweep.NameOf(mh, extra); return n; }
            var furn = new Dictionary<string, int>();
            var all = ents.ToList();
            if (arch.entitySets != null) foreach (var s in arch.entitySets) if (s?.Entities != null) all.AddRange(s.Entities);
            t.Ents = all.Count;
            foreach (var e in all) { var cl = InteriorRules.FurnitureClass(ModelOf(e.Data.archetypeName.Hash)); if (cl != null) furn[cl] = furn.TryGetValue(cl, out var n) ? n + 1 : 1; }
            (t.Tipo, t.Regla) = InteriorRules.Classify(t.Name, ymapName, furn);

            var roomOf = new Dictionary<int, int>();
            for (int r = 0; r < rooms.Length; r++)
            {
                var rm = rooms[r];
                t.R.Add(string.Join("|", "R", h, r, rm.RoomName ?? "", V(rm.BBMin.X, rm.BBMin.Y, rm.BBMin.Z), V(rm.BBMax.X, rm.BBMax.Y, rm.BBMax.Z)));
                if (rm.AttachedObjects != null) foreach (var idx in rm.AttachedObjects) if (!roomOf.ContainsKey((int)idx)) roomOf[(int)idx] = r;
            }
            var byRoom = new SortedDictionary<int, List<string>>();
            for (int i = 0; i < ents.Length; i++)
            {
                var d = ents[i].Data; uint mh = d.archetypeName.Hash;
                string model = ModelOf(mh), cl = InteriorRules.FurnitureClass(model);
                if (cl == null || Array.IndexOf(PointClasses, cl) < 0) continue;
                var fa = gfc.GetArchetype(mh);
                if (fa == null) continue;
                var q = d.rotation;
                if (1f - 2f * (q.X * q.X + q.Y * q.Y) < 0.95f) continue;
                float semi = Math.Min((fa.BBMax.X - fa.BBMin.X) * 0.5f, (fa.BBMax.Y - fa.BBMin.Y) * 0.5f);
                int room = roomOf.TryGetValue(i, out var rr) ? rr : -1;
                var p = d.position;
                if (!byRoom.TryGetValue(room, out var l)) byRoom[room] = l = new List<string>();
                l.Add(string.Join("|", "P", h, room, model, cl, V(p.X, p.Y, p.Z + fa.BBMax.Z), F(semi)));
            }
            int taken = 0;
            for (int round = 0; taken < 40; round++)
            {
                bool any = false;
                foreach (var kv in byRoom)
                    if (round < kv.Value.Count && taken < 40) { t.P.Add(kv.Value[round]); taken++; any = true; }
                if (!any) break;
            }
            return t;
        }

        private static void WriteCoverage(string outDir, List<Inst> insts, Dictionary<uint, TypeInfo> types, List<string> bad, int read)
        {
            var sb = new StringBuilder();
            int tt = types.Count;
            sb.AppendLine($"ymap leidos={read} ilegibles={bad.Count}");
            sb.AppendLine($"instancias={insts.Count} tipos={tt}");
            sb.AppendLine($"instancias activas={insts.Count(i => i.Activo == 1)} script={insts.Count(i => i.Script == 1)}");
            sb.AppendLine($"tipos sin ytyp={types.Values.Count(t => t.SinYtyp)}");
            sb.AppendLine($"tipos sin puntos P={types.Values.Count(t => t.P.Count == 0)}");
            sb.AppendLine("\n== por tipo (tipos / instancias)");
            foreach (var g in types.Values.GroupBy(t => t.Tipo).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal))
            {
                var hs = new HashSet<uint>(g.Select(t => t.Hash));
                sb.AppendLine($"{g.Key}: {g.Count()} / {insts.Count(i => hs.Contains(i.Hash))}");
            }
            sb.AppendLine("\n== por regla");
            foreach (var g in types.Values.GroupBy(t => t.Regla).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal))
                sb.AppendLine($"{g.Key}: {g.Count()}");
            var otros = types.Values.Where(t => t.Tipo == "otro").OrderBy(t => t.Name, StringComparer.Ordinal).ToList();
            sb.AppendLine($"\n== otro: {otros.Count} tipos ({(tt == 0 ? 0 : 100.0 * otros.Count / tt).ToString("F1", Inv)} %)");
            foreach (var t in otros) sb.AppendLine($"{t.Name} (instancias {insts.Count(i => i.Hash == t.Hash)}, ents {t.Ents}, ytyp {(t.SinYtyp ? 0 : 1)})");
            sb.AppendLine("\n== filas de interiores.csv sin instancia a menos de 60 m");
            var csv = Path.GetFullPath(Path.Combine(outDir, "interiores.csv"));
            if (File.Exists(csv))
                foreach (var l in File.ReadAllLines(csv).Skip(1))
                {
                    var c = l.Split('|'); if (c.Length < 7) continue;
                    var p = c[6].Split(';'); if (p.Length < 3) continue;
                    if (!float.TryParse(p[0], NumberStyles.Float, Inv, out var x) || !float.TryParse(p[1], NumberStyles.Float, Inv, out var y) || !float.TryParse(p[2], NumberStyles.Float, Inv, out var z)) continue;
                    if (!insts.Any(i => (i.X - x) * (i.X - x) + (i.Y - y) * (i.Y - y) + (i.Z - z) * (i.Z - z) < 3600f)) sb.AppendLine(c[0] + " " + c[6]);
                }
            else sb.AppendLine("(no existe " + csv + ")");
            sb.AppendLine("\n== ymap ilegibles");
            foreach (var b in bad.OrderBy(b => b, StringComparer.Ordinal)) sb.AppendLine(b);
            File.WriteAllText(Path.Combine(outDir, "mlo-cobertura.txt"), sb.ToString(), new UTF8Encoding(false));
        }
    }
}
