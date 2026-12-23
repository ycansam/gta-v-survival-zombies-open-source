using System;
using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>Estado (1-100) de cada prenda según su identidad; vale igual guardada en el ropero o puesta.</summary>
    internal static class GarmentWear
    {
        private static readonly Dictionary<string, int> Condition = new Dictionary<string, int>();

        public static string Key(int model, bool prop, int slot, int drawable, int texture) =>
            $"{model}.{(prop ? 1 : 0)}.{slot}.{drawable}.{texture}";

        public static int Get(string key) => Condition.TryGetValue(key, out int c) ? c : 100;

        /// <summary>Anota el estado de una prenda recién encontrada; la ya conocida conserva el suyo.</summary>
        public static void Found(string key, int condition)
        {
            if (!Condition.ContainsKey(key)) Condition[key] = Math.Max(1, Math.Min(100, condition));
        }

        /// <summary>Una prenda destrozada todavía protege algo.</summary>
        public static int Protect(int protection, string key) => (int)Math.Round(protection * (0.4 + 0.6 * Get(key) / 100.0));

        private static readonly HashSet<string> Stained = new HashSet<string>();

        public static bool Bloody(string key) => Stained.Contains(key);
        public static void Stain(string key) => Stained.Add(key);
        /// <summary>Lavar (lluvia o antiséptico); verdadero si había algo manchado.</summary>
        public static bool Wash()
        {
            bool any = Stained.Count > 0;
            Stained.Clear();
            return any;
        }
        public static bool AnyBloody => Stained.Count > 0;

        public static string StainLine => "ropa_sangre=" + string.Join(",", Stained);

        public static void LoadStains(IEnumerable<string> entries)
        {
            Stained.Clear();
            foreach (var key in entries) Stained.Add(key);
        }

        public static string SaveLine => "ropa_estado=" + string.Join(",", Condition.Where(p => p.Value < 100).Select(p => p.Key + ":" + p.Value));

        public static void Load(IEnumerable<string> entries)
        {
            Condition.Clear();
            foreach (var parts in entries.Select(e => e.Split(':')))
                if (parts.Length == 2 && int.TryParse(parts[1], out int c)) Found(parts[0], c);
        }

        public static void Clear()
        {
            Condition.Clear();
            Stained.Clear();
        }
    }
}
