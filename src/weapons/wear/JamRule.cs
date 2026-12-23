namespace UltimoRefugio.Weapons
{
    /// <summary>Cada cuánto se atasca un arma según su estado (datos puros). Usarla no la gasta.</summary>
    internal static class JamRule
    {
        public const float KitRestore = 45f;
        public const int ClearMs = 1500;

        public static double Chance(int condition) => condition >= 75 ? 0.0 : condition >= 45 ? 0.004 : 0.02;
    }
}
