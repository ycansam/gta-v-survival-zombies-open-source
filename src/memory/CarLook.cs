using System.Globalization;

namespace UltimoRefugio.Memory
{
    /// <summary>Postura y colores de un coche recordado: «cabeceo;alabeo;color1;color2».</summary>
    internal struct CarLook
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public float Pitch, Roll;
        public int Primary, Secondary;

        public string Write() => string.Format(Invariant, "{0:0.##};{1:0.##};{2};{3}", Pitch, Roll, Primary, Secondary);

        public static CarLook? Read(string text)
        {
            var p = (text ?? "").Split(';');
            var look = new CarLook();
            if (p.Length != 4 || !float.TryParse(p[0], NumberStyles.Float, Invariant, out look.Pitch)
                || !float.TryParse(p[1], NumberStyles.Float, Invariant, out look.Roll)
                || !int.TryParse(p[2], out look.Primary) || !int.TryParse(p[3], out look.Secondary)) return null;
            return look;
        }
    }
}
