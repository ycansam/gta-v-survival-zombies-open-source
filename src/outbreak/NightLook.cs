using System.IO;

namespace UltimoRefugio.Scenario
{
    /// <summary>
    /// Filtros para la noche a la intemperie. Cómo se ven depende del equipo y de los ajustes, así que
    /// se eligen jugando y se recuerda el elegido.
    /// </summary>
    internal sealed class NightLook
    {
        private static readonly (string Name, string Modifier, string Extra)[] Looks =
        {
            // La noche oscura la ponen los archivos de mods (tools/nightpatch); el filtro es un extra.
            ("sin filtro", null, null),
            ("muy oscura + interior sin luces", "superDARK", "int_extlight_none_dark"),
            ("sin luz ambiente", "NoAmbientmult", null),
            ("muy oscura", "superDARK", null),
            ("interior sin luces", "int_extlight_none_dark", null),
            ("interior sin luces, suave", "int_extlight_none", null),
        };

        private readonly string _path;
        // "interior sin luces": el elegido jugando, sobre los archivos de mods.
        private const int Default = 4;
        private int _index = Default;

        public NightLook(string path)
        {
            _path = path;
            if (File.Exists(path) && int.TryParse(File.ReadAllText(path), out int saved) && saved >= 0)
                _index = saved % Looks.Length;
        }

        public string Modifier => Looks[_index].Modifier;
        /// <summary>Segundo filtro que se suma al primero, o ninguno.</summary>
        public string Extra => Looks[_index].Extra;

        public string Next()
        {
            _index = (_index + 1) % Looks.Length;
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            File.WriteAllText(_path, _index.ToString());
            return $"Noche {_index + 1}/{Looks.Length}: {Looks[_index].Name}";
        }
    }
}
