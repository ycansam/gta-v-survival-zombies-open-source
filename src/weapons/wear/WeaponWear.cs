using System.Collections.Generic;

namespace UltimoRefugio.Weapons
{
    /// <summary>
    /// Estado (1-100) de las armas que lleva el jugador, por hash. Viaja con <c>WeaponData</c>: se anota al dar el arma
    /// y se lee al capturarla, así que no tiene guardado propio.
    /// </summary>
    internal static class WeaponWear
    {
        private static readonly Dictionary<uint, float> Condition = new Dictionary<uint, float>();

        public static int Get(uint weapon) => Condition.TryGetValue(weapon, out float c) ? (int)c : 100;
        public static void Set(uint weapon, float value) => Condition[weapon] = value < 1f ? 1f : value > 100f ? 100f : value;
        public static void Add(uint weapon, float amount) => Set(weapon, (Condition.TryGetValue(weapon, out float c) ? c : 100f) + amount);
        public static void Clear() => Condition.Clear();
    }
}
