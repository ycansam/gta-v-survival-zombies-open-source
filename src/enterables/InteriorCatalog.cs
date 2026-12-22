using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GTA.Math;

namespace UltimoRefugio.Enterables
{
    /// <summary>Lee el catálogo de interiores; sin archivo solo quedan los tres interiores del modo historia.</summary>
    internal static class InteriorCatalog
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Interiores del juego base que existen sin IPL (coordenadas sin verificar).</summary>
        public static readonly InteriorDef[] Story =
        {
            Def("hist_franklin", "Casa de Franklin", -10f, -1437f, 31.1f),
            Def("hist_michael", "Casa de Michael", -805f, 176f, 72.7f),
            Def("hist_floyd", "Apartamento de Floyd", -1150.7f, -1520.7f, 10.6f),
        };

        public static List<InteriorDef> All { get; private set; } = new List<InteriorDef>();

        public static void Load(string path)
        {
            All = new List<InteriorDef>();
            if (!File.Exists(path)) return;
            foreach (string raw in File.ReadAllLines(path))
            {
                if (raw.StartsWith("#") || raw.Trim().Length == 0) continue;
                var c = raw.Split('|');
                if (c.Length < 10 || !Point(c[6], out var center, true)) continue;
                var def = new InteriorDef
                {
                    Id = c[0], Name = c[1], Type = c[2], Center = center, Origin = c[9],
                    Ipls = c[3].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries),
                    Playable = c[8] == "1",
                    Direct = c.Length > 10 && c[10] == "1",
                };
                if (Point(c[5], out var door, false)) def.Door = door;
                All.Add(def);
            }
        }

        /// <summary>
        /// Interiores sin puerta propia que sirven de destino a otras puertas del mismo tipo. Los que tienen puerta propia
        /// (apartamentos, mansiones) solo se entran por ella: no se asignan a casas halladas en otra zona.
        /// </summary>
        public static InteriorDef Shell(string type, int hash)
        {
            var pool = All.Where(d => d.Playable && d.Type == type && !d.Door.HasValue).ToList();
            return pool.Count == 0 ? Story[Math.Abs(hash) % Story.Length] : pool[Math.Abs(hash) % pool.Count];
        }

        private static InteriorDef Def(string id, string name, float x, float y, float z) =>
            new InteriorDef { Id = id, Name = name, Type = "vivienda", Center = new Vector3(x, y, z), Playable = true, Origin = "historia" };

        // "x;y;z"; en la puerta, z vacía = pendiente del suelo (se marca con NaN).
        private static bool Point(string text, out Vector3 point, bool needZ)
        {
            point = Vector3.Zero;
            var p = text.Split(';');
            if (p.Length != 3 || !float.TryParse(p[0], NumberStyles.Float, Inv, out float x)
                || !float.TryParse(p[1], NumberStyles.Float, Inv, out float y)) return false;
            float z = float.NaN;
            if (p[2].Length > 0 && !float.TryParse(p[2], NumberStyles.Float, Inv, out z)) return false;
            if (needZ && float.IsNaN(z)) return false;
            point = new Vector3(x, y, z);
            return true;
        }
    }
}
