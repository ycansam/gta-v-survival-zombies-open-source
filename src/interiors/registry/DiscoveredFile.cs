using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA.Math;

namespace UltimoRefugio.Interiors.Registry
{
    /// <summary>Anota en interiores-descubiertos.txt los interiores que no están en el registro, sin duplicar.</summary>
    internal sealed class DiscoveredFile
    {
        private readonly string _path;
        private readonly HashSet<uint> _known = new HashSet<uint>();

        public DiscoveredFile(string folder)
        {
            _path = Path.Combine(folder, "interiores-descubiertos.txt");
            try
            {
                if (!File.Exists(_path)) return;
                foreach (string line in File.ReadLines(_path))
                {
                    string[] f = line.Split('|');
                    if (f.Length > 0 && uint.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out uint h)) _known.Add(h);
                }
            }
            catch (Exception) { }
        }

        public void Add(uint hash, Vector3 pos)
        {
            if (hash == 0 || !_known.Add(hash)) return;
            try
            {
                string line = string.Format(CultureInfo.InvariantCulture, "{0}|{1:0.##};{2:0.##};{3:0.##}|{4:yyyy-MM-dd HH:mm}",
                    hash, pos.X, pos.Y, pos.Z, DateTime.Now);
                File.AppendAllText(_path, line + Environment.NewLine);
            }
            catch (IOException) { }
        }
    }
}
