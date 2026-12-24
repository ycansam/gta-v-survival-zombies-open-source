using System.Collections.Generic;
using UltimoRefugio.Items;

namespace LootSim
{
    /// <summary>Lo soltado en el suelo caduca a los 10 minutos jugados y el plazo sobrevive al guardado.</summary>
    internal static class ExpiryChecks
    {
        public static void Run(List<string> failures)
        {
            void Check(bool ok, string what)
            {
                if (!ok) failures.Add("caducidad: " + what);
            }

            var life = new GroundLife();
            Check(!life.Elapse(599, false), "se borra antes de los 10 minutos");
            Check(life.Elapse(1, false), "no se borra a los 10 minutos");

            var seen = new GroundLife();
            Check(!seen.Elapse(600, true) && !seen.Elapse(59, true), "se borra a la vista dentro del margen");
            Check(seen.Elapse(1, true), "a la vista aguanta más de un minuto extra");

            var clock = new PlayClock();
            clock.Advance(100, false);
            Check(clock.Take() == 0, "la primera lectura cuenta tiempo");
            clock.Advance(100.2, false);
            clock.Advance(100.4, true);
            clock.Advance(5000, false);
            double played = clock.Take();
            Check(System.Math.Abs(played - (0.2 + PlayClock.MaxStep)) < 1e-6, "cuenta la pausa o el juego cerrado: " + played);
            Check(clock.Take() == 0, "se cuenta dos veces");

            var stack = new ItemStack(ItemCatalog.Get("bandage"), 2);
            Check(GroundRules.Read(GroundRules.Write(stack, 1f, 2f, 3f, 125.5), out _, out _, out _, out _, out double left)
                && left == 125.5, "el plazo no vuelve igual del guardado");
            Check(GroundRules.Read(ItemSerializer.Write(stack) + ":1;2;3", out _, out _, out _, out float z, out left)
                && z == 3f && double.IsPositiveInfinity(left), "el suelo de una partida antigua debe quedar sin caducidad");
            Check(!GroundRules.Read(ItemSerializer.Write(stack) + ":1;2;3;roto", out _, out _, out _, out _), "admite un plazo dañado");

            Check(ExpiryRules.Expires(ItemCatalog.Get("bandage")), "una venda no caduca");
            foreach (var id in UltimoRefugio.Stories.StoryLedger.Uniques)
                Check(!ExpiryRules.Expires(ItemCatalog.Get(id)), "caduca la pieza única " + id);
        }
    }
}
