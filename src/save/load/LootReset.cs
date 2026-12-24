using System;
using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Saves.Loading
{
    /// <summary>
    /// Cuando cambian las tablas de botín, cada partida olvida una vez lo ya saqueado para que se vuelva a sortear.
    /// Nada con contenido se toca: puede ser del jugador. Sin tipos del juego.
    /// </summary>
    internal static class LootReset
    {
        /// <summary>Subir para volver a reiniciar el botín de todas las partidas.</summary>
        public const int Version = 1;
        private const string Key = "loot";

        public static string SaveLine => Key + "=" + Version;

        public static void Apply(Dictionary<string, string> data)
        {
            if (data.Count == 0 || data.TryGetValue(Key, out var text) && int.TryParse(text, out int done) && done >= Version) return;
            data[Key] = Version.ToString();
            data.Remove("looted");
            // Del interior se olvida lo cogido, no el ciclo: los muebles con cosas se reconocen por él.
            if (data.TryGetValue("interiores", out var sites)) data["interiores"] = string.Join(",", sites.Split(',').Select(Forget));
            // Las celdas quedan vencidas, no borradas: así no se amontona sobre lo que aún está en el suelo.
            if (data.TryGetValue("cells", out var cells)) data["cells"] = string.Join(",", cells.Split(',').Select(Expire));
            string mine = data.TryGetValue("mycar", out var car) && car.Length > 0 ? "stash:" + car + ":" : null;
            foreach (var key in data.Keys.ToList())
                if (key.StartsWith("cont:", StringComparison.Ordinal) && Empty(data[key], 4)
                    || key.StartsWith("stash:", StringComparison.Ordinal) && Empty(data[key], 3)
                    && !key.StartsWith("stash:mision-", StringComparison.Ordinal)
                    && (mine == null || !key.StartsWith(mine, StringComparison.Ordinal)))
                    data.Remove(key);
        }

        // «clave:ciclo:segundos:cogidos».
        private static string Forget(string site)
        {
            var parts = site.Split(':');
            return parts.Length < 3 ? site : parts[0] + ":" + parts[1] + ":" + parts[2] + ":";
        }

        private static string Expire(string cell)
        {
            var parts = cell.Split(':');
            return parts[0].Length == 0 ? cell : parts[0] + ":0:" + (parts.Length > 2 ? parts[2] : "0");
        }

        // El contenido es el último campo del registro.
        private static bool Empty(string value, int fields)
        {
            var parts = value.Split(new[] { ';' }, fields);
            return parts.Length < fields || parts[fields - 1].Length == 0;
        }
    }
}
