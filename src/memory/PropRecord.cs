using System.Globalization;
using GTA.Math;

namespace UltimoRefugio.Memory
{
    /// <summary>Un objeto del mundo que el jugador ha movido: modelo, posición y rotación donde quedó.</summary>
    internal sealed class PropRecord
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public string Id;
        public int Model;
        public Vector3 Position, Rotation;

        public string Serialize() => string.Format(Invariant, "{0}|{1}|{2};{3};{4};{5};{6};{7}",
            Id, Model, Position.X, Position.Y, Position.Z, Rotation.X, Rotation.Y, Rotation.Z);

        public static PropRecord Parse(string text)
        {
            var parts = text.Split('|');
            if (parts.Length != 3) return null;
            var n = parts[2].Split(';');
            var v = new float[6];
            if (n.Length != 6 || !int.TryParse(parts[1], out int model)) return null;
            for (int i = 0; i < 6; i++)
                if (!float.TryParse(n[i], NumberStyles.Float, Invariant, out v[i])) return null;
            return new PropRecord
            {
                Id = parts[0], Model = model,
                Position = new Vector3(v[0], v[1], v[2]), Rotation = new Vector3(v[3], v[4], v[5]),
            };
        }
    }
}
