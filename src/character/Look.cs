using System.Linq;

namespace UltimoRefugio.Character
{
    /// <summary>Aspecto elegido. Custom falso significa jugar con el personaje de la historia.</summary>
    internal sealed class Look
    {
        public static readonly string[] Fields =
            { "Sexo", "Cara del padre", "Cara de la madre", "Parecido", "Peinado", "Color de pelo", "Ropa", "Pantalones", "Zapatos" };
        private static readonly int[] Limits = { 2, 21, 21, 11, 24, 30, 5, 12, 12 };

        private readonly int[] _values = { 0, 0, 0, 5, 3, 3, 0, 0, 1 };

        public bool Custom { get; set; }

        public int this[int field] => _values[field];

        public bool Female => _values[0] == 1;

        public void Change(int field, int step) =>
            _values[field] = (_values[field] + step + Limits[field]) % Limits[field];

        public string Describe(int field) =>
            field == 0 ? (Female ? "Mujer" : "Hombre") : $"{_values[field] + 1} / {Limits[field]}";

        public string Serialize() => Custom ? string.Join(",", _values) : "historia";

        /// <summary>Falso si la partida aún no tiene personaje elegido.</summary>
        public bool Load(string text)
        {
            Custom = false;
            if (text == "historia") return true;
            var parts = (text ?? "").Split(',');
            if (parts.Length != _values.Length || !parts.All(p => int.TryParse(p, out _))) return false;
            for (int i = 0; i < parts.Length; i++) _values[i] = int.Parse(parts[i]) % Limits[i];
            Custom = true;
            return true;
        }
    }
}
