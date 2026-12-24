using System;

namespace UltimoRefugio.Infected
{
    /// <summary>Cuántos infectados nuevos entran en una zona ya conocida. Sin tipos del juego.</summary>
    internal static class RegrowRules
    {
        /// <param name="topUp">Censo que no viene de un guardado exacto: se rellenan los huecos de golpe.</param>
        /// <param name="due">Ya pasó su plazo desde la última baja o reposición.</param>
        public static int ToAdd(bool topUp, int capacity, int waiting, int alive, bool due, bool farEnough)
        {
            int missing = Math.Max(0, capacity - waiting - alive);
            return topUp ? missing : due && farEnough ? Math.Min(1, missing) : 0;
        }
    }
}
