using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace UltimoRefugio.Memory
{
    /// <summary>Un JSON de la partida: la semilla y una línea por elemento.</summary>
    internal static class WorldFile
    {
        private sealed class Document<T>
        {
            public int seed { get; set; }
            public List<T> elementos { get; set; }
        }

        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        /// <summary>Nulo si no existe, está dañado o es de otra partida.</summary>
        public static List<T> Read<T>(string path, int seed)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var document = Json.Deserialize<Document<T>>(File.ReadAllText(path));
                return document != null && document.seed == seed ? document.elementos : null;
            }
            catch (System.ArgumentException)
            {
                return null;
            }
        }

        public static void Write<T>(string path, int seed, IEnumerable<T> elements)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, $"{{\"seed\":{seed},\"elementos\":[\n"
                + string.Join(",\n", elements.Select(e => Json.Serialize(e))) + "\n]}\n");
        }
    }
}
