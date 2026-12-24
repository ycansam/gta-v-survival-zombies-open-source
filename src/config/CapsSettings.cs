using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace UltimoRefugio.Config
{
    /// <summary>
    /// Topes de entidades que se impone el mod, en <c>limites.ini</c> (<c>clave=valor</c>). Los valores de serie son los
    /// de siempre; los «ampliados» solo valen si el juego tiene de verdad la reserva de objetos grande. Insert recarga.
    /// </summary>
    internal static class CapsSettings
    {
        /// <summary>Capacidad de objetos a partir de la cual valen los topes ampliados.</summary>
        public const int ExpandedPropPool = 3300;

        /// <summary>Peds + vehículos + objetos: ScriptHookV fija los handles en 3072.</summary>
        public const int HandleCeiling = 3072;

        private static readonly (string Key, int Value, int Min, int Max, string Help)[] Rows =
        {
            ("peds_duro", 205, 40, 340, "personajes vivos como mucho; por encima de unos 250 el juego se ha cerrado"),
            ("horda_tope", 300, 20, 340, "infectados con cuerpo como mucho (además manda peds_duro)"),
            ("vehiculos_max", 120, 20, 290, "vehículos como mucho; el juego dejaba de crearlos hacia 128"),
            ("vehiculos_escenario", 105, 10, 280, "a partir de aquí el decorado no crea más vehículos"),
            ("objetos_limite", 1900, 500, 2200, "objetos del mundo con la reserva de serie (unos 2300)"),
            ("objetos_limite_ampliado", 2400, 500, 2900, "objetos si la reserva del juego llega a 3300 o más"),
            ("entidades_total", 3000, 500, 3000, "peds + vehículos + objetos; no pasar de 3000"),
            ("decorado_props", 1000, 0, 2500, "piezas de decorado con la reserva de serie"),
            ("decorado_props_ampliado", 1300, 0, 2500, "piezas de decorado con la reserva ampliada"),
            ("decorado_pradera", 1250, 0, 2500, "sublímite de praderas"),
            ("decorado_arboles", 170, 0, 1000, "sublímite de árboles"),
            ("mapas_externos", 450, 0, 1500, "objetos de mapas XML vivos a la vez"),
            ("cadaveres_blando", 24, 0, 150, "cadáveres antes de retirar los antiguos"),
            ("cadaveres_duro", 32, 0, 200, "tope de cadáveres en custodia"),
            ("suelo_objetos", 2500, 100, 10000, "objetos tirados en el suelo que se recuerdan"),
            ("estres_peds_max", 256, 0, 400, "prueba de estrés: último escalón de personajes (a 340 el juego se congela)"),
            ("estres_objetos_max", 4000, 0, 8000, "prueba de estrés: último escalón de objetos (nunca pasa de la reserva)"),
            ("estres_vehiculos_max", 200, 0, 300, "prueba de estrés: último escalón de vehículos"),
        };

        private const string LabelKey = "etiqueta";
        private static readonly Dictionary<string, int> Values = new Dictionary<string, int>();

        /// <summary>Nombre del perfil que se está probando; va en el CSV de la prueba de estrés.</summary>
        public static string Label { get; private set; } = "base";

        public static int Get(string key)
        {
            if (Values.TryGetValue(key, out int value)) return value;
            foreach (var row in Rows)
                if (row.Key == key) return row.Value;
            throw new ArgumentException("Tope desconocido: " + key);
        }

        public static void Parse(IEnumerable<string> lines)
        {
            Values.Clear();
            Label = "base";
            foreach (var line in lines)
            {
                var p = line.Split('#')[0].Split('=');
                if (p.Length != 2) continue;
                string key = p[0].Trim().ToLowerInvariant(), text = p[1].Trim();
                if (key == LabelKey) { if (text.Length > 0) Label = text.Replace(',', ' '); continue; }
                if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v)) continue;
                foreach (var row in Rows)
                    if (row.Key == key) Values[key] = Math.Max(row.Min, Math.Min(row.Max, v));
            }
        }

        public static IEnumerable<string> DefaultFile()
        {
            yield return "# Topes de entidades de Último Refugio. Insert recarga el mod.";
            yield return "# nombre del perfil en el CSV de la prueba de estrés";
            yield return LabelKey + "=base";
            foreach (var row in Rows)
            {
                yield return "# " + row.Help;
                yield return row.Key + "=" + row.Value.ToString(CultureInfo.InvariantCulture);
            }
        }

        public static void Load(string folder)
        {
            try
            {
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, "limites.ini");
                if (!File.Exists(path)) File.WriteAllLines(path, DefaultFile());
                Parse(File.ReadAllLines(path));
            }
            catch (IOException) { Values.Clear(); }
            catch (UnauthorizedAccessException) { Values.Clear(); }
        }

        private static bool Expanded(int propCapacity) => propCapacity >= ExpandedPropPool;

        /// <summary>Objetos del mundo como mucho para una reserva dada: nunca a menos de 300 de llenarla.</summary>
        public static int PropLimit(int capacity)
        {
            int limit = Expanded(capacity) ? Math.Max(Get("objetos_limite"), Get("objetos_limite_ampliado")) : Get("objetos_limite");
            return capacity > 0 ? Math.Min(limit, capacity - 300) : limit;
        }

        public static int DecorProps(int propCapacity) =>
            Expanded(propCapacity) ? Math.Max(Get("decorado_props"), Get("decorado_props_ampliado")) : Get("decorado_props");

        public static bool EntitiesFit(int peds, int vehicles, int props) =>
            peds + vehicles + props < Math.Min(Get("entidades_total"), HandleCeiling);
    }
}
