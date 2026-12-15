using System.Text.RegularExpressions;

namespace NightPatch
{
    /// <summary>Amplía cuántos personajes admite el juego a la vez (de serie, 256).</summary>
    internal static class PedLimit
    {
        private const int Peds = 450;

        public static string Raise(string gameconfig) => Regex.Replace(gameconfig,
            @"(<PoolName>Peds</PoolName>\s*<PoolSize value="")\d+", "${1}" + Peds);
    }
}
