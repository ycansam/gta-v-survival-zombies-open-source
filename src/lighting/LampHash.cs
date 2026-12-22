namespace UltimoRefugio.Lighting
{
    /// <summary>Mezcla determinista de enteros: misma entrada, mismo resultado en cada partida con la misma semilla.</summary>
    internal static class LampHash
    {
        public static uint Of(int a, int b, int c, int d)
        {
            unchecked
            {
                uint h = (uint)a * 2654435761u;
                h = (h ^ (uint)b) * 73856093u;
                h = (h ^ (uint)c) * 19349663u;
                h = (h ^ (uint)d) * 83492791u;
                return h ^ (h >> 15);
            }
        }

        public static uint Mix(uint id, int salt) => Of((int)id, salt, 0x5bd1, 17);
    }
}
