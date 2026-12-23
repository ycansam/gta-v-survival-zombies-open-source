namespace UltimoRefugio.Resources
{
    /// <summary>Qué aporta y qué daña comer o beber algo según su estado.</summary>
    internal static class Consumption
    {
        public static (float Portion, int Damage) Of(int condition) =>
            condition >= 75 ? (1f, 0) : condition >= 40 ? (0.6f, 0) : (0.35f, 12);
    }
}
