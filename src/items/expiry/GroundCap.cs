using System;
using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Items
{
    /// <summary>Con el suelo lleno, qué se olvida: lo que ya iba a caducar antes que el botín del mundo.</summary>
    internal static class GroundCap
    {
        /// <param name="items">Del más antiguo al más nuevo.</param>
        public static T Victim<T>(IEnumerable<T> items, Func<T, bool> canGo, Func<T, bool> temporary) where T : class
        {
            var candidates = items.Where(canGo).ToList();
            return candidates.FirstOrDefault(temporary) ?? candidates.FirstOrDefault();
        }
    }
}
