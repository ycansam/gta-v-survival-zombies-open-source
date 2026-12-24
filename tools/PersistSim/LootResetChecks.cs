using System;
using System.Collections.Generic;
using UltimoRefugio.Saves.Loading;

namespace PersistSim
{
    internal static class LootResetChecks
    {
        public static void Run(Action<bool, string> check)
        {
            var data = new Dictionary<string, string>
            {
                ["mycar"] = "u1", ["cells"] = "1_2:900:0,s3:40:2", ["looted"] = "100:50", ["interiores"] = "a:0:90:1",
                ["items"] = "x", ["slots"] = "bandage:1:0:",
                ["cont:vacio"] = "0;8;15;", ["cont:lleno"] = "0;8;15;bandage:1:0:",
                ["stash:u2:T"] = "20;100;", ["stash:u2:G"] = "3;3;soda:1:0:",
                ["stash:u1:T"] = "20;100;", ["stash:mision-furgo:T"] = "20;100;",
            };
            LootReset.Apply(data);
            check(!data.ContainsKey("looted") && data["interiores"] == "a:0:90:", "botín: cajas e interiores reiniciados sin perder el ciclo");
            check(data["cells"] == "1_2:0:0,s3:0:2", "botín: celdas vencidas sin perder el ciclo");
            check(!data.ContainsKey("cont:vacio") && !data.ContainsKey("stash:u2:T"), "botín: lo vaciado se vuelve a sortear");
            check(data.ContainsKey("cont:lleno") && data.ContainsKey("stash:u2:G"), "botín: lo que tiene algo no se toca");
            check(data.ContainsKey("stash:u1:T") && data.ContainsKey("stash:mision-furgo:T"), "botín: coche propio y de misión intactos");
            check(data["items"] == "x" && data["slots"] == "bandage:1:0:" && data["loot"] == "1", "botín: mochila y suelo intactos");
            data["looted"] = "100:50";
            LootReset.Apply(data);
            check(data.ContainsKey("looted"), "botín: solo una vez por partida");
            var fresh = new Dictionary<string, string>();
            LootReset.Apply(fresh);
            check(fresh.Count == 0, "botín: una partida nueva sigue vacía");
        }
    }
}
