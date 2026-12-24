using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CodeWalker.GameFiles;

namespace NightPatch
{
    internal static class Program
    {
        private const string Update = @"update\update.rpf";

        // Latin-1 conserva cada byte que no se toca.
        private static readonly Encoding Latin = Encoding.GetEncoding(28591);

        private const string Usage = "Uso: NightPatch <carpeta de GTA V> [--informe] [--peds N]";

        /// <summary>
        /// Crea mods\update\update.rpf con la noche oscura, los pools ampliados y los paquetes de mods registrados.
        /// Con --informe solo lee el original y muestra los límites: no escribe nada.
        /// </summary>
        private static int Main(string[] args)
        {
            if (!TryParse(args, out string game, out bool report, out int peds))
            {
                Console.Error.WriteLine(Usage);
                return 1;
            }
            GTA5Keys.LoadFromPath(game);
            return report ? Report(game, peds) : Patch(game, peds);
        }

        private static bool TryParse(string[] args, out string game, out bool report, out int peds)
        {
            game = null;
            report = false;
            peds = PoolLimits.DefaultPeds;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--informe") report = true;
                else if (args[i] == "--peds")
                {
                    if (++i >= args.Length || !int.TryParse(args[i], out peds) || peds < 1) return false;
                }
                else if (game == null && !args[i].StartsWith("--")) game = args[i];
                else return false;
            }
            return game != null && File.Exists(Path.Combine(game, "GTA5.exe"));
        }

        private static int Report(string game, int peds)
        {
            // Se abre el original sin desbloquearlo: desbloquear reescribe el archivo.
            var archive = new Archive(Path.Combine(game, Update));
            int found = 0;
            foreach (var entry in archive.Files(path => path.EndsWith(@"\gameconfig.xml")))
            {
                LimitReport.Print(entry.Path, Latin.GetString(archive.Read(entry)), peds);
                found++;
            }
            Console.WriteLine($"{found} gameconfig.xml leídos; no se ha escrito nada.");
            return found > 0 ? 0 : 2;
        }

        private static int Patch(string game, int peds)
        {
            string original = Path.Combine(game, Update), copy = Path.Combine(game, "mods", Update);
            // Siempre se parte del original: repetir el parche no oscurece dos veces.
            Directory.CreateDirectory(Path.GetDirectoryName(copy));
            File.Copy(original, copy, true);
            new FileInfo(copy).IsReadOnly = false;

            var archive = new Archive(copy);
            archive.Unlock();
            int changed = 0;
            var pools = new List<PoolChange>();
            foreach (var entry in archive.Files(Wanted))
            {
                string before = Latin.GetString(archive.Read(entry));
                string after = entry.NameLower == "gameconfig.xml" ? PoolLimits.Raise(before, peds, pools)
                    : entry.NameLower == "dlclist.xml" ? DlcList.Register(before, game)
                    : entry.NameLower.EndsWith(".dat") ? Darken.Visual(before) : Darken.Weather(before);
                if (after == before) continue;
                archive.Write(entry, Latin.GetBytes(after));
                Console.WriteLine(entry.Path);
                changed++;
            }
            foreach (var pool in pools) Console.WriteLine($"{pool.Name}: {pool.Before} -> {pool.After}");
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
