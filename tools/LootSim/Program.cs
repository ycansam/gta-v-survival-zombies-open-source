using System;
using System.Linq;
using UltimoRefugio.Items;

namespace LootSim
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--tabla") { ProbabilityTable.Write(args[1]); return 0; }
            Checks.Tables();
            Checks.Catalog();
            SlotChecks.Run();
            ConditionChecks.Run(Checks.Failures);
            ContainerChecks.Run(Checks.Failures);
            BalanceChecks.Run(Checks.Failures);
            DuplicationChecks.Run(Checks.Failures);
            Sites.Run(Checks.Failures);
            WorldChecks.Run(Checks.Failures);
            ExpiryChecks.Run(Checks.Failures);
            BackpackChecks.Run(Checks.Failures);
            AmmoFeedChecks.Run(Checks.Failures);
            SnapshotChecks.Run(Checks.Failures);
            LiquidChecks.Run(Checks.Failures);
            if (Checks.Failures.Count == 0)
            {
                Checks.Sampling();
                Checks.Balance();
                Print();
            }
            foreach (var failure in Checks.Failures) Console.WriteLine("FALLO " + failure);
            Console.WriteLine($"{Checks.Failures.Count} fallos");
            return Checks.Failures.Count == 0 ? 0 : 1;
        }

        private static void Print()
        {
            var rows = Checks.Reference();
            var headers = new[] { "melé", "superv", "pistola", "mun+acc", "ropa+", "rara" };
            Console.WriteLine($"{"lugar",-14}" + string.Concat(headers.Select(h => $"{h,8}")) + $"{"resto",8}");
            foreach (LootPlace place in Enum.GetValues(typeof(LootPlace)))
            {
                var values = rows.Select(r => Checks.Share(place, r.Groups)).ToArray();
                Console.WriteLine($"{place,-14}" + string.Concat(values.Select(v => $"{v,8:0.#}")) + $"{Math.Max(0f, 100f - values.Sum()),8:0.#}");
            }
            Console.WriteLine($"{"media civil",-14}" + string.Concat(rows.Select(r => $"{Checks.CivilShare(r.Groups),8:0.0}")));
            Console.WriteLine("accesorios: " + string.Join(" · ", Enum.GetValues(typeof(LootPlace)).Cast<LootPlace>()
                .Select(p => $"{p} {Checks.Share(p, LootGroup.Attachment):0.#}%")));
        }
    }
}
