using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GTA.Math;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Memory
{
    /// <summary>Dónde se montó cada campamento y hacia dónde mira: se elige una vez por partida.</summary>
    internal sealed class SiteMemory
    {
        private const float Clear = 11f;
        private const int Rays = 12;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private readonly Dictionary<string, Vector3> _sites = new Dictionary<string, Vector3>();
        private readonly string _path;

        public SiteMemory(string path)
        {
            _path = path;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!File.Exists(path)) return;
            foreach (var p in File.ReadAllLines(path).Select(l => l.Split('|')).Where(p => p.Length == 4))
                if (float.TryParse(p[1], NumberStyles.Float, Invariant, out float x)
                    && float.TryParse(p[2], NumberStyles.Float, Invariant, out float y)
                    && float.TryParse(p[3], NumberStyles.Float, Invariant, out float z))
                {
                    _sites[p[0]] = new Vector3(x, y, z);
                    // Solo los campamentos: las fortalezas tienen su propio terreno.
                    if (IsCamp(new Vector3(x, y, z))) Config.CampZones.Add(new Vector3(x, y, z));
                }
        }

        /// <summary>El hueco más despejado cerca del punto pedido; falso si el suelo aún no está cargado.</summary>
        public bool Find(Vector3 wanted, out Vector3 site)
        {
            string key = $"{(int)wanted.X};{(int)wanted.Y}";
            if (_sites.TryGetValue(key, out site)) return true;
            int best = -1;
            foreach (float ring in new[] { 0f, 10f, 20f, 30f })
            {
                for (int i = 0; i < (ring == 0f ? 1 : 8); i++)
                {
                    var near = wanted + Placement.Rotate(new Vector3(ring, 0f, 0f), i * Math.PI / 4);
                    if (!Spawn.Ground(near, out var ground)) continue;
                    int open = Openness(ground);
                    // A igualdad gana el más cercano.
                    if (open <= best) continue;
                    best = open;
                    site = ground;
                }
                if (best == Rays) break;
            }
            if (best < 0) return false;
            _sites[key] = site;
            if (IsCamp(site)) Config.CampZones.Add(site);
            File.AppendAllLines(_path, new[] { string.Format(Invariant, "{0}|{1}|{2}|{3}", key, site.X, site.Y, site.Z) });
            return true;
        }

        private static bool IsCamp(Vector3 site) =>
            Config.CampZones.Homes.Any(h => h.DistanceTo2D(site) < 35f);

        private static int Openness(Vector3 center)
        {
            int open = 0;
            for (int i = 0; i < Rays; i++)
                if (Placement.Open(center, center + Placement.Rotate(new Vector3(Clear, 0f, 0f), i * Math.PI * 2 / Rays), out _)) open++;
            return open;
        }
    }
}
