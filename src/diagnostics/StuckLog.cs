using System;
using System.IO;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>Apunta dónde y por qué un camión se queda atascado, para poder mirarlo después.</summary>
    internal static class StuckLog
    {
        public static string Path { get; set; }

        /// <summary>Traza continua (una línea por segundo y camión cercano), para verlos en vivo.</summary>
        public static string TracePath { get; set; }

        private static readonly string[] _recent = new string[40];
        private static int _recentAt;

        /// <summary>Las últimas líneas escritas (de cualquier registro), para el informe de cierre brusco.</summary>
        public static string[] Recent()
        {
            var list = new System.Collections.Generic.List<string>();
            for (int i = 0; i < _recent.Length; i++)
            {
                string line = _recent[(_recentAt + i) % _recent.Length];
                if (line != null) list.Add(line);
            }
            return list.ToArray();
        }

        private static void Remember(string line) => _recent[_recentAt++ % _recent.Length] = line;

        public static void Trace(string line)
        {
            if (TracePath == null) return;
            Remember($"{DateTime.Now:HH:mm:ss} {line}");
            try
            {
                File.AppendAllText(TracePath, $"{DateTime.Now:HH:mm:ss} {line}{Environment.NewLine}");
            }
            catch (IOException) { }
        }

        private static int _writes;

        // Con más de 6 MB el archivo pasa a «.antes» y empieza otro: no crece sin fin.
        private static void Rotate(string path)
        {
            if (++_writes % 200 != 0) return;
            var info = new FileInfo(path);
            if (!info.Exists || info.Length < 6000000) return;
            File.Delete(path + ".antes");
            File.Move(path, path + ".antes");
        }

        public static void Add(Vector3 at, string status)
        {
            if (Path == null) return;
            Remember($"{DateTime.Now:HH:mm:ss} ({at.X:0},{at.Y:0},{at.Z:0}) {status}");
            try
            {
                Rotate(Path);
                File.AppendAllText(Path, $"{DateTime.Now:HH:mm:ss} ({at.X:0},{at.Y:0},{at.Z:0}) {status}{Environment.NewLine}");
            }
            catch (IOException) { }
        }
    }
}
