namespace UltimoRefugio.Decor
{
    /// <summary>
    /// Modelos que no se colocan nunca como decorado. Tras añadir la vegetación nueva, el juego se cerró dos veces seguidas en el hilo de
    /// dibujado (`d3d11.dll` en la pila): entre los modelos aceptados había `proc_*` (arquetipos del sistema procedural del juego, no pensados
    /// para crearse como objeto) y `h4_prop_*` (DLC de Cayo Perico, con sus texturas en otro paquete).
    /// Los `*_nxg*` son parches de maleza de ~10 m de ancho pensados para el terreno, no para crearse en masa; los cierres siguientes
    /// (mismo punto del código del juego, en dos zonas distintas del mapa) cayeron justo tras crear decorado de ese tipo.
    /// </summary>
    internal static class DecorBan
    {
        // Modelos cuyo shader es grass_batch (búfer de instancias, el tipo de recurso que falla en GTA5.exe+0x13f36b4): tools\mappack\salida-shaders.txt.
        // Se vetan siempre, además de los «weed», por orden del usuario.
        private static readonly System.Collections.Generic.HashSet<string> GrassBatch = new System.Collections.Generic.HashSet<string>
        {
            "prop_grass_001_a", "prop_grass_ca", "prop_grass_da", "proc_sml_reeds_01", "proc_sml_reeds_01b", "proc_sml_reeds_01c",
            "prop_fernba", "prop_fernbb", "prop_small_bushyba", "proc_brittlebush_01", "proc_leafybush_01", "proc_scrub_bush01",
            "h4_prop_bush_fern_low_01", "h4_prop_bush_fern_tall_cc", "h4_prop_bush_mang_low_aa", "h4_prop_bush_mang_low_ab",
            "h4_prop_bush_seagrape_low_01", "h4_prop_bush_buddleia_low_01",
        };

        // Maleza y marihuana (cualquier modelo con «weed» en el nombre): nunca, no es decorado de entorno.
        // El resto de vetos (proc_*, h4_*, mph4_*, *_nxg* y vetos.txt) es opcional: con vetos=1 en interruptores.txt.
        public static bool Is(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (name.ToLowerInvariant().Contains("weed") || GrassBatch.Contains(name.ToLowerInvariant())) return true;
            if (!UltimoRefugio.Diagnostics.Switches.Opt("vetos")) return false;
            return name.StartsWith("proc_") || name.StartsWith("h4_") || name.StartsWith("mph4_") || name.Contains("_nxg") || InFile(name);
        }

        // vetos.txt (carpeta de datos del mod): un nombre de modelo por línea; con * al final es un prefijo; # comenta.
        // Sirve para bisecar el cierre del juego sin recompilar. Se lee una vez por carga del mod.
        private static System.Collections.Generic.HashSet<string> _names;
        private static System.Collections.Generic.List<string> _prefixes;
        private static string _folder;

        private static bool InFile(string name)
        {
            string folder = UltimoRefugio.Diagnostics.Switches.Folder;
            if (folder == null) return false;
            if (_folder != folder) Load(folder);
            string key = name.ToLowerInvariant();
            if (_names.Contains(key)) return true;
            foreach (string prefix in _prefixes) if (key.StartsWith(prefix)) return true;
            return false;
        }

        private static void Load(string folder)
        {
            _folder = folder;
            _names = new System.Collections.Generic.HashSet<string>();
            _prefixes = new System.Collections.Generic.List<string>();
            try
            {
                string path = System.IO.Path.Combine(folder, "vetos.txt");
                if (!System.IO.File.Exists(path)) return;
                foreach (string raw in System.IO.File.ReadAllLines(path))
                {
                    string line = raw.Trim().ToLowerInvariant();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    if (line.EndsWith("*")) _prefixes.Add(line.Substring(0, line.Length - 1));
                    else _names.Add(line);
                }
            }
            catch (System.Exception) { }
        }
    }
}
