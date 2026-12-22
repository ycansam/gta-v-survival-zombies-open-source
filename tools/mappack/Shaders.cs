using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CodeWalker.GameFiles;

namespace MapPack
{
    /// <summary>Lista, por modelo, sus shaders y marca SOSPECHOSO el que usa un .fxc con variables Buffer/UAVBuffer.</summary>
    internal static class Shaders
    {
        public static int Run(string game, string modelsFile, string output)
        {
            GTA5Keys.LoadFromPath(game);
            var gfc = new GameFileCache(2147483648, 10, game, false, "", false, "");
            gfc.LoadVehicles = false; gfc.LoadPeds = false; gfc.LoadAudio = false;
            gfc.EnableDlc = true;
            gfc.Init(s => { }, s => Console.Error.WriteLine(s));

            // .fxc con variables Buffer/UAVBuffer, indexados por hash de "<nombre>.sps"
            var bad = new Dictionary<uint, string>();
            int fxcs = 0;
            foreach (var rpf in gfc.AllRpfs)
                foreach (var e in rpf.AllEntries.OfType<RpfFileEntry>())
                {
                    if (!e.NameLower.EndsWith(".fxc")) continue;
                    fxcs++;
                    FxcFile f;
                    try { f = gfc.RpfMan.GetFile<FxcFile>(e); } catch (Exception ex) { Console.Error.WriteLine("fxc " + e.Name + ": " + ex.Message); continue; }
                    if (f == null) continue;
                    var vars = new[] { f.Variables1, f.Variables2, f.GlobalVariables }.Where(v => v != null).SelectMany(v => v)
                        .Where(v => v.Type == FxcVariableType.Buffer || v.Type == FxcVariableType.UAVBuffer).ToList();
                    if (vars.Count == 0) continue;
                    string desc = e.Name + " [" + string.Join(", ", vars.Select(v => v.Type + ":" + (v.Name1 ?? v.Name2))) + "]";
                    bad[JenkHash.GenHash(e.NameLower.Substring(0, e.NameLower.Length - 4) + ".sps")] = desc;
                }

            var sb = new StringBuilder();
            sb.AppendLine($"# {fxcs} fxc revisados; con Buffer/UAVBuffer: {bad.Count}");
            foreach (var b in bad.Values.OrderBy(x => x)) sb.AppendLine("# FXC-BUFFER " + b);

            int found = 0, missing = 0, susp = 0;
            foreach (var raw in File.ReadAllLines(modelsFile))
            {
                string name = raw.Trim();
                if (name.Length == 0 || name.StartsWith("#")) continue;
                uint h = JenkHash.GenHash(name.ToLowerInvariant());
                DrawableBase d = null; string src = null;
                var ey = gfc.GetYdrEntry(h);
                if (ey != null) { d = gfc.RpfMan.GetFile<YdrFile>(ey)?.Drawable; src = "ydr"; }
                if (d == null) { var ed = gfc.GetYddEntry(h); if (ed != null) { d = gfc.RpfMan.GetFile<YddFile>(ed)?.Drawables?.FirstOrDefault(); src = "ydd"; } }
                if (d == null) { var ef = gfc.GetYftEntry(h); if (ef != null) { d = gfc.RpfMan.GetFile<YftFile>(ef)?.Fragment?.Drawable; src = "yft"; } }
                if (d == null) { sb.AppendLine(name + ": NO ENCONTRADO"); missing++; continue; }
                found++;
                var dm = d.DrawableModels;
                string lods = $"lods H={dm?.High?.Length ?? 0} M={dm?.Med?.Length ?? 0} L={dm?.Low?.Length ?? 0} VL={dm?.VLow?.Length ?? 0} dist={d.LodDistHigh:F0}/{d.LodDistMed:F0}/{d.LodDistLow:F0}/{d.LodDistVlow:F0}";
                var shs = d.ShaderGroup?.Shaders?.data_items ?? new ShaderFX[0];
                var flagged = shs.Where(s => bad.ContainsKey(s.FileName.Hash)).ToList();
                if (flagged.Count > 0) susp++;
                sb.AppendLine($"{name}: {src} {lods}{(flagged.Count > 0 ? " SOSPECHOSO" : "")}");
                foreach (var s in shs)
                    sb.AppendLine($"    {s.Name} / {s.FileName}{(bad.TryGetValue(s.FileName.Hash, out var why) ? "  <- " + why : "")}");
            }
            sb.AppendLine($"# encontrados={found} no_encontrados={missing} sospechosos={susp}");
            File.WriteAllText(output, sb.ToString());
            Console.WriteLine($"{found} encontrados, {missing} NO ENCONTRADO, {susp} SOSPECHOSO -> {output}");
            return 0;
        }
    }
}
