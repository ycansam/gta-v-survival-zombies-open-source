using System;
using System.Collections.Generic;

namespace ActionSim
{
    internal static class Program
    {
        private static int Main()
        {
            var failures = new List<string>();
            int total = 0;
            void Check(bool ok, string what)
            {
                total++;
                if (!ok) failures.Add(what);
            }
            StateChecks.Run(Check);
            InputChecks.Run(Check);
            ModelChecks.Run(Check);
            AmmoChecks.Run(Check);
            BanditChecks.Run(Check);
            PursuitChecks.Run(Check);
            DoorChecks.Run(Check);
            RefuelChecks.Run(Check);
            foreach (var failure in failures) Console.WriteLine("FALLO " + failure);
            Console.WriteLine($"{total} comprobaciones, {failures.Count} fallos");
            return failures.Count == 0 ? 0 : 1;
        }
    }
}
