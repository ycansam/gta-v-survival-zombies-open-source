using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace UltimoRefugio.Saves
{
    /// <summary>
    /// Texto del archivo de partida: un JSON con versión, suma de comprobación y las secciones clave/valor de cada
    /// sistema. También lee el formato antiguo de líneas <c>clave=valor</c>.
    /// </summary>
    internal static class SaveCodec
    {
        public const int Version = 2;
        private const string Format = "ultimo-refugio";

        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        public static string Write(IDictionary<string, string> data) => Json.Serialize(new Dictionary<string, object>
        {
            ["formato"] = Format,
            ["version"] = Version,
            ["guardado"] = DateTime.Now.ToString("s", CultureInfo.InvariantCulture),
            ["suma"] = Sum(data),
            ["datos"] = data,
        });

        /// <returns>Falso si está vacío, cortado, alterado o es de una versión posterior.</returns>
        public static bool TryRead(string text, out Dictionary<string, string> data, out bool legacy)
        {
            data = null;
            legacy = false;
            if (string.IsNullOrWhiteSpace(text) || text.IndexOf('\0') >= 0) return false;
            if (text.TrimStart().StartsWith("{")) return TryReadJson(text, out data);
            legacy = true;
            data = FromLines(text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries));
            return data.Count > 0;
        }

        /// <summary>Líneas <c>clave=valor</c> a secciones; si una clave se repite, vale la última.</summary>
        public static Dictionary<string, string> FromLines(IEnumerable<string> lines)
        {
            var data = new Dictionary<string, string>();
            foreach (var parts in lines.Select(l => l.Split(new[] { '=' }, 2)).Where(p => p.Length == 2))
                data[parts[0]] = parts[1];
            return data;
        }

        private static bool TryReadJson(string text, out Dictionary<string, string> data)
        {
            data = null;
            try
            {
                if (!(Json.DeserializeObject(text) is Dictionary<string, object> root)
                    || !root.TryGetValue("formato", out var format) || !Format.Equals(format)
                    || !root.TryGetValue("version", out var version) || !(version is int number) || number > Version
                    || !root.TryGetValue("datos", out var sections) || !(sections is Dictionary<string, object> values)
                    || !root.TryGetValue("suma", out var sum)) return false;
                var read = values.ToDictionary(p => p.Key, p => p.Value as string ?? "");
                if (!Sum(read).Equals(sum)) return false;
                data = read;
                return true;
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
        }

        private static string Sum(IDictionary<string, string> data)
        {
            uint hash = 2166136261;
            foreach (var key in data.Keys.OrderBy(k => k, StringComparer.Ordinal))
                foreach (char c in key + "=" + data[key] + "\n") hash = unchecked((hash ^ c) * 16777619);
            return hash.ToString("x8", CultureInfo.InvariantCulture);
        }
    }
}
