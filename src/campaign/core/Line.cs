namespace UltimoRefugio.Campaign
{
    /// <summary>Una frase. <see cref="Id"/> nombra la grabación opcional <c>voces/&lt;id&gt;.wav</c>.</summary>
    internal sealed class Line
    {
        public string Id, Speaker, Text;
    }

    internal static class Reading
    {
        /// <summary>Tiempo en pantalla según lo largo de la frase.</summary>
        public static float Seconds(string text) => System.Math.Max(2.5f, System.Math.Min(9f, 1.2f + text.Length * 0.065f));
    }
}
