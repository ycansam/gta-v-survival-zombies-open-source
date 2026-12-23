using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace UltimoRefugio.Config
{
    /// <summary>
    /// Ajustes del botín en un único archivo (<c>botin.ini</c>, `clave=valor`). Todo son multiplicadores sobre
    /// los valores del mod; 1 es el equilibrio de serie. Si no existe se crea con esos valores.
    /// </summary>
    internal static class LootTuning
    {
        private static readonly (string Key, float Value, string Help)[] Defaults =
        {
            ("dificultad", 1f, "1 normal; 2 encuentras la mitad; 0.5 el doble (tiradas en coches, muebles e interiores)"),
            ("vacios", 1f, "probabilidad de que un mueble o compartimento esté vacío"),
            ("tiempo_busqueda", 1f, "duración de cada registro"),
            ("ruido_busqueda", 1f, "alcance del ruido al registrar"),
            ("reposicion", 1f, "tiempo hasta que el mundo exterior se repone"),
            ("sucesos", 1f, "tiempo entre sucesos con suministros; 0 los apaga"),
            ("peso_comun", 1f, "frecuencia de cada rareza"),
            ("peso_poco_comun", 1f, ""),
            ("peso_raro", 1f, ""),
            ("peso_muy_raro", 1f, ""),
            ("peso_epico", 1f, ""),
            ("peso_legendario", 1f, ""),
        };

        private static readonly Dictionary<string, float> Values = new Dictionary<string, float>();

        /// <summary>Claves finas por familia: cada una multiplica a su parte del botín.</summary>
        private static readonly (string Prefix, string Help, string[] Names)[] Families =
        {
            ("grupo_", "frecuencia de cada grupo de objetos", new[] { "melee", "commongun", "raregun", "ammo", "attachment", "clothing", "backpack",
                "medicine", "food", "drink", "fuel", "tool", "building", "scrap", "mechanical", "electronic", "gear", "special" }),
            ("tiempo_", "duración por tipo de registro", new[] { "corpse", "glovebox", "crate", "trunk", "furniture", "safe" }),
            ("vacio_", "probabilidad de vacío por mueble", new[] { "safe", "fridge", "freezer", "medicinecabinet", "wardrobe", "locker",
                "drawers", "desk", "cabinet", "shelf", "luggage", "bin", "box", "table" }),
            ("zona_", "cantidad en el mundo exterior por zona", new[] { "residential", "commercial", "industrial", "military", "medical",
                "luxury", "road", "rural" }),
            ("", "botín de cadáveres, coches y sucesos", new[] { "cadaveres", "vehiculos", "botin_sucesos", "conjuntos" }),
        };

        public static float Get(string prefix, object name) => Get(prefix + name.ToString().ToLowerInvariant());

        public static float Get(string key)
        {
            if (Values.TryGetValue(key, out float value)) return value;
            foreach (var row in Defaults)
                if (row.Key == key) return row.Value;
            return 1f;
        }

        /// <summary>Tiradas ajustadas por la dificultad.</summary>
        public static int Rolls(int rolls) => rolls <= 0 ? 0 : Math.Max(1, (int)Math.Round(rolls / Math.Max(0.1f, Get("dificultad"))));

        public static void Parse(IEnumerable<string> lines)
        {
            Values.Clear();
            foreach (var line in lines)
            {
                var p = line.Split('#')[0].Split('=');
                if (p.Length == 2 && float.TryParse(p[1].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                    Values[p[0].Trim()] = Math.Max(0f, Math.Min(10f, v));
            }
        }

        public static void Load(string folder)
        {
            try
            {
                string path = Path.Combine(folder, "botin.ini");
                if (!File.Exists(path))
                {
                    var lines = new List<string> { "# Ajustes del botín de Último Refugio. Insert recarga el mod." };
                    foreach (var row in Defaults)
                    {
                        if (row.Help.Length > 0) lines.Add("# " + row.Help);
                        lines.Add(row.Key + "=" + row.Value.ToString(CultureInfo.InvariantCulture));
                    }
                    foreach (var family in Families)
                    {
                        lines.Add("# " + family.Help);
                        foreach (var name in family.Names) lines.Add(family.Prefix + name + "=1");
                    }
                    File.WriteAllLines(path, lines);
                }
                Parse(File.ReadAllLines(path));
            }
            catch (IOException) { Values.Clear(); }
            catch (UnauthorizedAccessException) { Values.Clear(); }
        }
    }
}
