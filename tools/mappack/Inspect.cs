using System;
using System.IO;
using System.Linq;
using System.Text;
using CodeWalker.GameFiles;

namespace MapPack
{
    /// <summary>Lista un .rpf y vuelca (opcional) los archivos de texto; sirve de comprobación final.</summary>
    internal static class Inspect
    {
        public static int Run(string game, string rpfPath, bool dump)
        {
            GTA5Keys.LoadFromPath(game);
            var rpf = new RpfFile(rpfPath, Path.GetFileName(rpfPath));
            rpf.ScanStructure(null, e => Console.Error.WriteLine(e));
            Walk(rpf, dump);
            return 0;
        }

        private static void Walk(RpfFile rpf, bool dump)
        {
            foreach (var f in rpf.AllEntries.OfType<RpfFileEntry>())
            {
                Console.WriteLine($"{f.Path}  [{f.GetType().Name}] {f.GetFileSize()}");
                if (dump && (f.NameLower.EndsWith(".xml") || f.NameLower.EndsWith(".meta")))
                    Console.WriteLine(Encoding.UTF8.GetString(rpf.ExtractFile(f)));
            }
            if (rpf.Children != null) foreach (var c in rpf.Children) Walk(c, dump);
        }
    }
}
