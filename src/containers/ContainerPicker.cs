using System;
using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Containers
{
    /// <summary>Qué muebles de un interior se pueden registrar: los de más interés, sin amontonarse y con tope.</summary>
    internal static class ContainerPicker
    {
        public const int Max = 20;
        private const float Separation = 1.1f;

        public static List<(int Index, ContainerKind Kind)> Pick(IList<(string Name, float X, float Y, float Z)> spots)
        {
            var picked = new List<(int Index, ContainerKind Kind)>();
            var candidates = Enumerable.Range(0, spots.Count)
                .Select(i => (Index: i, Kind: ContainerClassifier.Of(spots[i].Name)))
                .Where(c => c.Kind != null).OrderBy(c => c.Kind.Value).ThenBy(c => c.Index);
            foreach (var c in candidates)
            {
                if (picked.Count >= Max) break;
                var kind = c.Kind.Value;
                int limit = kind == ContainerKind.Box ? 5 : kind == ContainerKind.Table ? 3 : Max;
                if (picked.Count(p => p.Kind == kind) >= limit) continue;
                var at = spots[c.Index];
                if (picked.Any(p => Math.Abs(spots[p.Index].X - at.X) < Separation && Math.Abs(spots[p.Index].Y - at.Y) < Separation
                    && Math.Abs(spots[p.Index].Z - at.Z) < Separation)) continue;
                picked.Add((c.Index, kind));
            }
            return picked;
        }
    }
}
