using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CodeWalker.GameFiles;

namespace MapPack
{
    /// <summary>Ida y vuelta de cada .ymap y nombres únicos frente a otros paquetes y al update.rpf original.</summary>
    internal static class Verify
    {
        public static int Run(string game, string ymapRoot, string[] otherRpfs)
        {
            GTA5Keys.LoadFromPath(game);
            var mine = new Dictionary<string, string>();
            int bad = 0, ents = 0;
            foreach (var f in Directory.GetFiles(ymapRoot, "*.ymap", SearchOption.AllDirectories))
            {
                string n = Path.GetFileName(f).ToLowerInvariant();
                if (mine.ContainsKey(n)) { Console.WriteLine("REPETIDO entre mis ymap: " + n); bad++; }
                mine[n] = f;
                try
                {
                    var y = YmapWriter.Read(File.ReadAllBytes(f));
                    if (y.AllEntities == null || y.AllEntities.Length == 0) throw new Exception("sin entidades");
                    ents += y.AllEntities.Length;
                }
                catch (Exception e) { Console.WriteLine($"ERROR leyendo {f}: {e.Message}"); bad++; }
            }
            Console.WriteLine($"{mine.Count} ymap releídos, {ents} entidades, {bad} problemas");
            foreach (var r in otherRpfs)
            {
                var rpf = new RpfFile(r, Path.GetFileName(r));
                rpf.ScanStructure(null, e => { });
                var names = new HashSet<string>();
                Collect(rpf, names);
                var clash = mine.Keys.Where(names.Contains).ToList();
                Console.WriteLine($"{Path.GetFileName(r)}: {names.Count} ymap; coincidencias: {(clash.Count == 0 ? "ninguna" : string.Join(",", clash))}");
                bad += clash.Count;
            }
            return bad == 0 ? 0 : 3;
        }

        private static void Collect(RpfFile rpf, HashSet<string> names)
        {
            foreach (var e in rpf.AllEntries.OfType<RpfFileEntry>()) if (e.NameLower.EndsWith(".ymap")) names.Add(e.NameLower);
            if (rpf.Children != null) foreach (var c in rpf.Children) Collect(c, names);
        }
    }
}
