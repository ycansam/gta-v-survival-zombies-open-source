using System.Globalization;

namespace UltimoRefugio.Items
{
    /// <summary>
    /// Texto del guardado de dónde está algo tirado: <c>x;y;z</c> si no caduca y <c>x;y;z;restante;t</c> si sí.
    /// Las partidas antiguas traían el plazo sin marca, también en el botín del mundo: se leen como sin caducidad.
    /// </summary>
    internal static class GroundSpot
    {
        public static string Write(float x, float y, float z, double left) =>
            double.IsPositiveInfinity(left) ? string.Format(CultureInfo.InvariantCulture, "{0};{1};{2}", x, y, z)
                : string.Format(CultureInfo.InvariantCulture, "{0};{1};{2};{3:0.#};t", x, y, z, left);

        public static bool Read(string text, out float x, out float y, out float z, out double left)
        {
            x = y = z = 0f;
            left = double.PositiveInfinity;
            var p = text.Split(';');
            double old;
            if (p.Length == 4 && !double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out old)) return false;
            if (p.Length == 5 && (p[4] != "t" || !double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out left))) return false;
            return p.Length >= 3 && p.Length <= 5
                && float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y)
                && float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z);
        }
    }
}
