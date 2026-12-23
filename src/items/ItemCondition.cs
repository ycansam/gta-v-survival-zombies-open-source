using System;

namespace UltimoRefugio.Items
{
    /// <summary>Estado de conservación (1-100). Valores fijos para que los montones iguales se junten.</summary>
    internal static class ItemCondition
    {
        public const int Best = 100, Stale = 50, Spoiled = 25;

        /// <summary>Solo lo que tiene efecto real.</summary>
        public static bool Tracks(ItemDef def) =>
            def.Category == ItemCategory.Food || def.Category == ItemCategory.Drink || def.IsWeapon;

        public static int Roll(double roll, float quality)
        {
            double q = Math.Max(0f, Math.Min(1f, quality));
            double fresh = 0.45 + 0.35 * q, stale = 0.35 - 0.15 * q;
            return roll < fresh ? Best : roll < fresh + stale ? Stale : Spoiled;
        }

        /// <summary>Nulo si ese objeto no lleva estado.</summary>
        public static string Name(ItemStack stack) => !Tracks(stack.Def) ? null
            : stack.Def.IsWeapon ? (stack.Condition >= 75 ? "Buen estado" : stack.Condition >= 45 ? "Desgastada" : "Oxidada")
            : stack.Condition >= 75 ? "Buen estado" : stack.Condition >= 40 ? "Pasado" : "Caducado";

        public static int Value(ItemStack stack) => !Tracks(stack.Def) ? stack.Def.Value
            : Math.Max(1, (int)Math.Round(stack.Def.Value * (0.3 + 0.7 * stack.Condition / 100.0)));

        public static string Detail(ItemStack stack)
        {
            string name = Name(stack), value = $"Valor de trueque {Value(stack)}";
            return name == null ? value : name + " · " + value;
        }
    }
}
