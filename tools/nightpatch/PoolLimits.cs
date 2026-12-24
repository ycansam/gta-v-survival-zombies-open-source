using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace NightPatch
{
    /// <summary>Un tamaño de pool encontrado en gameconfig.xml y el que se le pondría.</summary>
    internal sealed class PoolChange
    {
        public string Name;
        public int Before;
        public int After;
    }

    /// <summary>Amplía los pools de entidades de gameconfig.xml. Cambiar los valores aquí.</summary>
    internal static class PoolLimits
    {
        /// <summary>El juego trae 256; por encima de 340 la pila del hilo principal no aguanta.</summary>
        public const int DefaultPeds = 340;

        private const string PedPool = "Peds";

        /// <summary>Mínimos: nunca se baja un valor que ya sea mayor.</summary>
        public static readonly IReadOnlyDictionary<string, int> Minimum = new Dictionary<string, int>
        {
            { "Object", 3300 },
            { "fraginstgta", 5000 },
            { "phInstGta", 18000 },
            { "CMoveObject", 620 },
            { "AttachmentExtension", 860 },
            { "CEvent", 4200 },
            { "ctasksequencelist", 250 },
            { "CTask", 8192 },
            { "fwDynamicEntityComponent", 40000 },
            { "Dummy Object", 15000 },
        };

        public static Regex Entry(string name) => new Regex(
            $@"(<PoolName>\s*{Regex.Escape(name)}\s*</PoolName>\s*<PoolSize\s+value="")(\d+)", RegexOptions.IgnoreCase);

        /// <summary>Peds se fija (puede bajar); el resto queda en el mayor de los dos. No crea entradas.</summary>
        public static string Raise(string gameconfig, int peds, ICollection<PoolChange> changes)
        {
            gameconfig = Apply(gameconfig, PedPool, _ => peds, changes);
            foreach (var pool in Minimum)
                gameconfig = Apply(gameconfig, pool.Key, before => Math.Max(before, pool.Value), changes);
            return gameconfig;
        }

        private static string Apply(string xml, string name, Func<int, int> target, ICollection<PoolChange> changes) =>
            Entry(name).Replace(xml, match =>
            {
                int before = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
                int after = target(before);
                changes.Add(new PoolChange { Name = name, Before = before, After = after });
                return match.Groups[1].Value + after.ToString(CultureInfo.InvariantCulture);
            });
    }
}
