using System;
using System.IO;
using System.Text;
using CodeWalker.GameFiles;

namespace NightPatch
{
    internal static class Program
    {
        private const string Update = @"update\update.rpf";

        /// <summary>NightPatch &lt;carpeta del juego&gt;: crea mods\update\update.rpf con la noche oscura, más personajes y los paquetes de mods registrados.</summary>
        private static int Main(string[] args)
        {
            if (args.Length != 1 || !File.Exists(Path.Combine(args[0], "GTA5.exe")))
            {
                Console.Error.WriteLine("Uso: NightPatch <carpeta de GTA V>");
                return 1;
            }
            string original = Path.Combine(args[0], Update), copy = Path.Combine(args[0], "mods", Update);
            GTA5Keys.LoadFromPath(args[0]);
            // Siempre se parte del original: repetir el parche no oscurece dos veces.
            Directory.CreateDirectory(Path.GetDirectoryName(copy));
            File.Copy(original, copy, true);
            new FileInfo(copy).IsReadOnly = false;

            var archive = new Archive(copy);
            archive.Unlock();
            int changed = 0;
            foreach (var entry in archive.Files(Wanted))
            {
                // Latin-1 conserva cada byte que no se toca.
                var latin = Encoding.GetEncoding(28591);
                string before = latin.GetString(archive.Read(entry));
                string after = entry.NameLower == "gameconfig.xml" ? PedLimit.Raise(before)
                    : entry.NameLower == "dlclist.xml" ? DlcList.Register(before, args[0])
                    : entry.NameLower.EndsWith(".dat") ? Darken.Visual(before) : Darken.Weather(before);
                if (after == before) continue;
                archive.Write(entry, latin.GetBytes(after));
                Console.WriteLine(entry.Path);
                changed++;
            }
            Console.WriteLine($"{changed} archivos cambiados en {copy}");
            return changed > 0 ? 0 : 2;
        }

        private static bool Wanted(string path) =>
            path.EndsWith(@"common\data\visualsettings.dat")
            || path.EndsWith(@"common\data\dlclist.xml")
            || path.EndsWith(@"common\data\gameconfig.xml")
            || path.Contains(@"common\data\timecycle\w_") && path.EndsWith(".xml");
    }
}
