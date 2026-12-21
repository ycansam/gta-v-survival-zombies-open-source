using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Decor
{
    /// <summary>Resumen en traza.txt de lo que ModelProbe aceptó y rechazó, por tipo y por bioma (una vez al cargar modelos.txt).</summary>
    internal static class ModelReport
    {
        private const int NamesPerLine = 8;

        public static void Trace(Dictionary<DecorKind, List<string>> valid, List<string> rejected)
        {
            StuckLog.Trace("decor: aceptados " + string.Join(" ", valid.OrderBy(p => (int)p.Key).Select(p => p.Key + "=" + p.Value.Count)) + $" | rechazados {rejected.Count}");
            foreach (Biome biome in Enum.GetValues(typeof(Biome)))
            {
                if (biome == Biome.None || biome == Biome.Any) continue;
                var parts = valid.Where(p => IsFlora(p.Key)).OrderBy(p => (int)p.Key).Select(p => p.Key + "=" + p.Value.Count(n => (BiomeTags.For(n) & biome) != 0));
                StuckLog.Trace("decor: bioma " + biome + " " + string.Join(" ", parts));
            }
            Group("no existe", rejected.Where(r => r.EndsWith(";no existe")).Select(r => r.Split(';')[1]).ToList());
            Group("no carga", rejected.Where(r => r.EndsWith(";no carga")).Select(r => r.Split(';')[1]).ToList());
            Group("medida", rejected.Where(r => r.Contains(";demasiado")).Select(r => r.Split(';')[1] + "(" + r.Substring(r.LastIndexOf("alto=")) + ")").ToList());
        }

        private static bool IsFlora(DecorKind kind) => kind == DecorKind.Grass || kind == DecorKind.Weed || kind == DecorKind.Bush || kind == DecorKind.Tree;

        private static void Group(string label, List<string> names)
        {
            if (names.Count == 0) return;
            StuckLog.Trace($"decor: rechazados {label} ({names.Count})");
            for (int i = 0; i < names.Count; i += NamesPerLine) StuckLog.Trace("decor:   " + string.Join(" ", names.Skip(i).Take(NamesPerLine)));
        }
    }
}
