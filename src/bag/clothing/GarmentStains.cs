using System.Collections.Generic;

namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>Sangre de cada prenda según su identidad; vale igual guardada en el ropero o puesta.</summary>
    internal static class GarmentStains
    {
        private static readonly HashSet<string> Stained = new HashSet<string>();

        public static string Key(int model, bool prop, int slot, int drawable, int texture) =>
            $"{model}.{(prop ? 1 : 0)}.{slot}.{drawable}.{texture}";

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

        public static string SaveLine => "ropa_sangre=" + string.Join(",", Stained);

        public static void Load(IEnumerable<string> entries)
        {
            Stained.Clear();
            foreach (var key in entries) Stained.Add(key);
        }

        public static void Clear() => Stained.Clear();
    }
}
