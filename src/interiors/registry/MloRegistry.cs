using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace UltimoRefugio.Interiors.Registry
{
    /// <summary>Datos conocidos de un interior MLO.</summary>
    internal sealed class MloInfo
    {
        public uint Hash;
        public string Name = "";
        public string Type = "otro";
        public string Rule = "";
    }

    /// <summary>Índice por hash de mlo.txt (filas T) con correcciones de mlo-propios.txt (nombre|tipo). Archivos ausentes: registro vacío.</summary>
    internal sealed class MloRegistry
    {
        private readonly Dictionary<uint, MloInfo> _byHash = new Dictionary<uint, MloInfo>();

        public int Count => _byHash.Count;

        public MloRegistry(string folder)
        {
            try { LoadMlo(Path.Combine(folder, "mlo.txt")); } catch (Exception) { }
            try { LoadOwn(Path.Combine(folder, "mlo-propios.txt")); } catch (Exception) { }
        }

        public bool TryGet(uint hash, out MloInfo info) => _byHash.TryGetValue(hash, out info);

        private void LoadMlo(string path)
        {
            if (!File.Exists(path)) return;
            foreach (string line in File.ReadLines(path))
            {
                if (!line.StartsWith("T|")) continue;
                string[] f = line.Split('|');
                if (f.Length < 5 || !uint.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out uint hash)) continue;
                _byHash[hash] = new MloInfo { Hash = hash, Name = f[2], Type = f[3], Rule = f[4] };
            }
        }

        /// <summary>Cada línea: nombre|tipo. Manda sobre mlo.txt; si el nombre no existe se ignora.</summary>
        private void LoadOwn(string path)
        {
            if (!File.Exists(path)) return;
            foreach (string raw in File.ReadLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                string[] f = line.Split('|');
                if (f.Length < 2) continue;
                string name = f[0].Trim(), type = f[1].Trim();
                foreach (MloInfo info in _byHash.Values)
                    if (string.Equals(info.Name, name, StringComparison.OrdinalIgnoreCase)) info.Type = type;
            }
        }
    }
}
