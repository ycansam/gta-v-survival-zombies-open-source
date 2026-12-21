using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>
    /// Interruptores para bisecar cierres del juego sin recompilar: interruptores.txt con líneas clave=0|1.
    /// Una clave ausente cuenta como encendida (On) o apagada (Opt, para las opciones que empiezan desactivadas).
    /// </summary>
    internal static class Switches
    {
        private static readonly Dictionary<string, bool> Values = new Dictionary<string, bool>();
        private static string _loaded;

        /// <summary>Carpeta de datos del mod desde la que se cargaron los interruptores (null si aún no).</summary>
        public static string Folder => _loaded;

        public static void Load(string folder)
        {
            if (_loaded == folder) return;
            _loaded = folder;
            Values.Clear();
            try
            {
                string path = Path.Combine(folder, "interruptores.txt");
                if (!File.Exists(path)) return;
                foreach (string raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string value = line.Substring(eq + 1).Trim();
                    Values[key] = value == "1";
                }
            }
            catch (Exception) { }
        }

        /// <summary>Verdadero si la clave no existe o vale 1.</summary>
        public static bool On(string key) => !Values.TryGetValue(key, out bool v) || v;

        /// <summary>Opción desactivada por defecto: falso si falta.</summary>
        public static bool Opt(string key) => Values.TryGetValue(key, out bool v) && v;

        public static string Summary()
        {
            var off = Values.Where(p => !p.Value).Select(p => p.Key + "=0").ToList();
            var on = Values.Where(p => p.Value).Select(p => p.Key + "=1").ToList();
            var all = off.Concat(on).ToList();
            return all.Count == 0 ? "todo activo" : string.Join(" ", all);
        }
    }
}
