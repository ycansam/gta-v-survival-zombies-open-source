using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace UltimoRefugio.Decor
{
    /// <summary>Los edificios señalados (edificios.json junto al mod): se escribe una lista por defecto si falta.</summary>
    internal sealed class BuildingSites
    {
        public sealed class Site
        {
            public string nombre { get; set; }
            public float x { get; set; }
            public float y { get; set; }
            public float radio { get; set; }
        }

        private static Site S(string name, float x, float y, float radius) => new Site { nombre = name, x = x, y = y, radio = radius };

        // Coordenadas aproximadas, sin verificar.
        private static List<Site> Defaults() => new List<Site>
        {
            S("Maze Bank Tower", -75, -819, 35), S("Arcadius", -141, -620, 35), S("FIB", 136, -749, 40), S("Union Depository", 12, -700, 40),
            S("IAA", 115, -620, 30), S("Mile High Club", -150, -950, 35), S("Weazel News", -597, -929, 30), S("Weazel Plaza", -910, -450, 25),
            S("Richards Majestic", -1050, -480, 40), S("Maze Bank West", -1380, -480, 30), S("Lombank West", -1580, -560, 30),
            S("Del Perro Heights", -1450, -540, 25), S("Eclipse Towers", -775, 310, 25), S("Hospital Pillbox", 300, -585, 40),
        };

        public IReadOnlyList<Site> All { get; }

        public BuildingSites(string path)
        {
            var serializer = new JavaScriptSerializer();
            List<Site> list = null;
            try
            {
                if (File.Exists(path)) list = serializer.Deserialize<List<Site>>(File.ReadAllText(path));
                else File.WriteAllText(path, serializer.Serialize(Defaults()));
            }
            catch (Exception) { }
            All = list ?? Defaults();
        }
    }
}
