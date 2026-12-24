using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UltimoRefugio.Items;
using UltimoRefugio.Memory;
using UltimoRefugio.Saves;
using UltimoRefugio.Saves.Corpses;

namespace PersistSim
{
    /// <summary>Convierte una partida de verdad sobre una copia: el original no se toca.</summary>
    internal static class RealSaveChecks
    {
        public static void Run(string source, Action<bool, string> check)
        {
            string copy = Path.Combine(Path.GetTempPath(), "persistsim-" + Guid.NewGuid().ToString("N") + ".save");
            File.Copy(source, copy);
            try
            {
                var store = new SaveStore(copy, _ => { });
                var before = store.Read();
                store.Migrate();
                var after = store.Read();
                string name = Path.GetFileName(source);
                check(before.Count > 0 && before.Count == after.Count && before.All(p => after[p.Key] == p.Value), name + ": la migración cambia datos");
                Lines(after, "cars", e => CarRecord.Parse(e) != null, name, check);
                Lines(after, "props", e => PropRecord.Parse(e) != null, name, check);
                Lines(after, "corpses", e => CorpseRecord.Read(e) != null, name, check);
                Lines(after, "items", e => GroundRules.Read(e, out _, out _, out _, out _), name, check);
            }
            finally
            {
                foreach (var file in new[] { copy }.Concat(SaveStore.Companions.Select(s => copy + s))) File.Delete(file);
            }
        }

        private static void Lines(Dictionary<string, string> data, string key, Func<string, bool> readable, string name,
            Action<bool, string> check)
        {
            if (!data.TryGetValue(key, out var text)) return;
            var entries = text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            int bad = entries.Count(e => !readable(e));
            Console.WriteLine($"{name}: {key} {entries.Length - bad}/{entries.Length}");
            check(bad == 0, $"{name}: {bad} entradas de {key} sin leer");
        }
    }
}
