using System;
using System.IO;
using UltimoRefugio.Resources;

namespace PersistSim
{
    internal static class StarvationChecks
    {
        public static void Run(Action<bool, string> check)
        {
            string path = Path.GetTempFileName();
            var window = TimeSpan.FromMinutes(30);
            var rule = new StarvationDeaths(path, 3, window);
            var t = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            for (int i = 0; i < 3; i++)
                check(rule.Register(t.AddMinutes(i)) == ReviveNeeds.Saved, "hambre: las tres primeras cargan lo guardado " + i);
            // La cuenta sobrevive a otra instancia (cargar o reiniciar el mod).
            var again = new StarvationDeaths(path, 3, window);
            check(again.Register(t.AddMinutes(3)) == ReviveNeeds.Full, "hambre: la cuarta seguida llena las barras");
            check(again.Register(t.AddMinutes(4)) == ReviveNeeds.Saved && again.Count == 1, "hambre: tras llenar se cuenta de nuevo");
            again.Register(t.AddMinutes(5));
            again.Register(t.AddMinutes(6));
            check(again.Register(t.AddMinutes(60)) == ReviveNeeds.Saved && again.Count == 1, "hambre: las viejas no cuentan");
            File.WriteAllText(path, "basura\n");
            check(again.Register(t) == ReviveNeeds.Saved && again.Count == 1, "hambre: archivo ilegible");
            File.Delete(path);
        }
    }
}
