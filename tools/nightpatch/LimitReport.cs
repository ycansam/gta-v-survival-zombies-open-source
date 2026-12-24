using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace NightPatch
{
    /// <summary>Vuelca los límites de un gameconfig.xml y lo que cambiaría <see cref="PoolLimits"/>. No escribe nada.</summary>
    internal static class LimitReport
    {
        private static readonly string[] Settings = { "ArchiveCount", "PhysicalStreamingBuffer", "VirtualStreamingBuffer" };

        private static readonly string[] Watched =
        {
            "Peds", "Vehicles", "fwscriptguid", "CScriptEntityExtension", "TxdStore", "DrawableStore", "DwdStore",
            "FragmentStore", "MapDataStore", "StaticBounds", "IplStore", "fwArchetypePooledMap",
            "fwDynamicArchetypeComponent", "Building",
        };

        private static readonly Regex AnyPool = new Regex(
            @"<PoolName>([^<]*)</PoolName>\s*<PoolSize\s+value=""(\d+)");

        public static void Print(string path, string gameconfig, int peds)
        {
            Console.WriteLine($"== {path}");
            foreach (var setting in Settings)
            {
                var values = Regex.Matches(gameconfig, $@"<{setting}\s+value=""(\d+)""").Cast<Match>()
                    .Select(m => m.Groups[1].Value).ToList();
                Console.WriteLine($"  {setting}: {Join(values)}");
            }

            var changes = new List<PoolChange>();
            PoolLimits.Raise(gameconfig, peds, changes);
            Console.WriteLine("  Pools ampliados (original -> nuevo):");
            foreach (var name in new[] { "Peds" }.Concat(PoolLimits.Minimum.Keys))
            {
                var found = changes.Where(c => c.Name == name).Select(c => $"{c.Before} -> {c.After}").ToList();
                Console.WriteLine($"    {name}: {(found.Count > 0 ? Join(found) : "NO EXISTE (no se crea)")}");
            }

            Console.WriteLine("  Solo informativos (no se tocan):");
            foreach (var name in Watched.Where(n => n != "Peds"))
            {
                var values = PoolLimits.Entry(name).Matches(gameconfig).Cast<Match>().Select(m => m.Groups[2].Value).ToList();
                Console.WriteLine($"    {name}: {Join(values)}");
            }

            Console.WriteLine("  Todos los pools del original:");
            foreach (Match pool in AnyPool.Matches(gameconfig))
                Console.WriteLine($"    {pool.Groups[1].Value.Trim()}={pool.Groups[2].Value}");
        }

        private static string Join(IReadOnlyCollection<string> values) =>
            values.Count == 0 ? "no aparece" : string.Join(" | ", values);
    }
}
