using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UltimoRefugio.Saves;
using UltimoRefugio.Saves.Loading;

namespace PersistSim
{
    /// <summary>Ida y vuelta del archivo, migración, recuperación desde la copia y orden de carga.</summary>
    internal static class ArchiveChecks
    {
        public static void Run(Action<bool, string> check)
        {
            string folder = Path.Combine(Path.GetTempPath(), "persistsim-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try { Files(folder, check); }
            finally { Directory.Delete(folder, true); }
            Order(check);
        }

        private static void Files(string folder, Action<bool, string> check)
        {
            string path = Path.Combine(folder, "slot1.save");
            var store = new SaveStore(path, _ => { });
            check(store.Read().Count == 0, "sin archivo no es una partida nueva");

            string legacy = "seed=7\r\nhunger=43\r\nstash:g1:T=1;2;a=b\r\ncont:x#1=0;8;20;\r\npeople=Tomás|1.5;2;3|800\r\n";
            File.WriteAllText(path, legacy);
            var old = store.Read();
            check(old.Count == 5 && old["stash:g1:T"] == "1;2;a=b" && old["people"].StartsWith("Tomás"), "el formato antiguo no se lee igual");
            store.Migrate();
            check(File.ReadAllText(path).StartsWith("{"), "no migra a JSON");
            check(File.ReadAllText(path + ".antiguo") == legacy, "no conserva la partida antigua");
            check(Same(store.Read(), old), "tras migrar cambian los datos");

            var next = new Dictionary<string, string>(old) { ["hunger"] = "10", ["censo"] = "seed=7 v=10\nexacto\n0;0|", ["raro"] = "\"<ñ>\\" };
            store.Write(next);
            check(Same(store.Read(), next), "ida y vuelta: no vuelve igual (saltos de línea, comillas o tildes)");
            check(Same(Parse(path + ".bak"), old), "la copia .bak no es la partida anterior");
            check(!File.Exists(path + ".tmp"), "queda el temporal");

            File.WriteAllText(path, File.ReadAllText(path).Substring(0, 40));
            check(Same(store.Read(), old), "un archivo cortado no se recupera de la copia");
            File.WriteAllText(path, new string('\0', 200));
            check(Same(store.Read(), old), "un archivo a ceros no se recupera de la copia");
            File.Delete(path);
            check(SaveStore.Exists(path) && Same(store.Read(), old), "sin el principal no se usa la copia");

            store.Write(next);
            File.WriteAllText(path, File.ReadAllText(path).Replace("\"hunger\":\"10\"", "\"hunger\":\"99\""));
            check(Same(store.Read(), old), "un valor alterado pasa la suma de comprobación");
            store.Write(next);
            check(Same(Parse(path + ".bak"), old), "una partida dañada pisa la copia buena");
            check(File.Exists(path + ".corrupto"), "no aparta la dañada");

            File.WriteAllText(path, "{");
            File.WriteAllText(path + ".bak", "{");
            bool thrown = false;
            try { store.Read(); }
            catch (InvalidDataException) { thrown = true; }
            check(thrown, "con todo dañado se empezaría una partida nueva encima");
        }

        private static Dictionary<string, string> Parse(string path) =>
            SaveCodec.TryRead(File.ReadAllText(path), out var data, out _) ? data : new Dictionary<string, string>();

        private static bool Same(Dictionary<string, string> a, Dictionary<string, string> b) =>
            a.Count == b.Count && a.All(p => b.TryGetValue(p.Key, out var v) && v == p.Value);

        private static void Order(Action<bool, string> check)
        {
            var seen = new List<LoadPhase>();
            var load = new LoadPipeline(_ => { });
            foreach (LoadPhase phase in Enum.GetValues(typeof(LoadPhase)).Cast<LoadPhase>().Reverse()) load.Add(phase, () => seen.Add(phase));
            load.Run();
            check(seen.SequenceEqual(Enum.GetValues(typeof(LoadPhase)).Cast<LoadPhase>())
                && LoadPhase.Vehiculos < LoadPhase.Jugador && LoadPhase.Jugador < LoadPhase.Infectados
                && LoadPhase.Infectados < LoadPhase.Objetos && seen.Last() == LoadPhase.Reactivar, "la carga no sigue el orden fijado");
        }
    }
}
