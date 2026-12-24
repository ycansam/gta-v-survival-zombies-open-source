using System;
using System.Collections.Generic;

namespace PersistSim
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            var failures = new List<string>();
            int total = 0;
            void Check(bool ok, string what)
            {
                total++;
                if (!ok) failures.Add(what);
            }
            ArchiveChecks.Run(Check);
            WorldChecks.Run(Check);
            StarvationChecks.Run(Check);
            LootResetChecks.Run(Check);
            foreach (var path in args) RealSaveChecks.Run(path, Check);
            foreach (var failure in failures) Console.WriteLine("FALLO " + failure);
            Console.WriteLine($"{total} comprobaciones, {failures.Count} fallos");
            return failures.Count == 0 ? 0 : 1;
        }
    }
}
