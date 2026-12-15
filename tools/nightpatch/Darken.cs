using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace NightPatch
{
    /// <summary>Aplica <see cref="NightValues"/> al texto de los archivos del juego.</summary>
    internal static class Darken
    {
        private static readonly Regex Row = new Regex(@"<(?<tag>[a-z0-9_]+)>(?<values>[^<]+)</\k<tag>>");

        public static string Weather(string xml) => Row.Replace(xml, match =>
        {
            string tag = match.Groups["tag"].Value;
            bool scaled = NightValues.Scale.TryGetValue(tag, out float scale);
            bool fixedValue = NightValues.Set.TryGetValue(tag, out float target);
            var values = match.Groups["values"].Value.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (!scaled && !fixedValue || values.Length != NightValues.Weight.Length) return match.Value;
            var changed = values.Select((text, i) =>
            {
                float value = float.Parse(text, CultureInfo.InvariantCulture);
                float night = scaled ? value * scale : target;
                return (value + (night - value) * NightValues.Weight[i]).ToString("0.0000", CultureInfo.InvariantCulture);
            });
            return $"<{tag}> {string.Join(" ", changed)}</{tag}>";
        });

        public static string Visual(string text)
        {
            foreach (var pair in NightValues.Visual)
                text = Regex.Replace(text, $@"(?m)^({Regex.Escape(pair.Key)}[ \t]+)[0-9.\-]+", "${1}" + pair.Value);
            return text;
        }
    }
}
