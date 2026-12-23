namespace UltimoRefugio.Campaign
{
    /// <summary>Punto del mundo con orientación, sin depender de GTA (la campaña se simula fuera del juego).</summary>
    internal struct Spot
    {
        public readonly float X, Y, Z, Heading;

        public Spot(float x, float y, float z, float heading = 0f) { X = x; Y = y; Z = z; Heading = heading; }

        public Spot Off(float dx, float dy, float dz = 0f) => new Spot(X + dx, Y + dy, Z + dz, Heading);

        public Spot Face(float heading) => new Spot(X, Y, Z, heading);

        public float Distance(Spot other)
        {
            float dx = X - other.X, dy = Y - other.Y, dz = Z - other.Z;
            return (float)System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public float Flat(Spot other)
        {
            float dx = X - other.X, dy = Y - other.Y;
            return (float)System.Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
