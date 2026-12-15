using System.Globalization;
using GTA.Math;

namespace UltimoRefugio.Memory
{
    /// <summary>Un coche que el mundo recuerda: qué es, dónde está y en qué estado.</summary>
    internal sealed class CarRecord
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public string Id;
        public int Model;
        public Vector3 Position;
        public float Heading;
        /// <summary>-1 si aún no se ha usado: el estado sale de la zona donde está.</summary>
        public int Fuel = -1, Life = 100;

        public string Serialize() => string.Format(Invariant, "{0}|{1}|{2};{3};{4};{5}|{6}|{7}",
            Id, Model, Position.X, Position.Y, Position.Z, Heading, Fuel, Life);

        public static CarRecord Parse(string text)
        {
            var parts = text.Split('|');
            if (parts.Length != 5) return null;
            var at = parts[2].Split(';');
            var record = new CarRecord { Id = parts[0] };
            if (at.Length != 4 || !int.TryParse(parts[1], out record.Model)
                || !float.TryParse(at[0], NumberStyles.Float, Invariant, out float x)
                || !float.TryParse(at[1], NumberStyles.Float, Invariant, out float y)
                || !float.TryParse(at[2], NumberStyles.Float, Invariant, out float z)
                || !float.TryParse(at[3], NumberStyles.Float, Invariant, out record.Heading)
                || !int.TryParse(parts[3], out record.Fuel) || !int.TryParse(parts[4], out record.Life)) return null;
            record.Position = new Vector3(x, y, z);
            return record;
        }
    }
}
