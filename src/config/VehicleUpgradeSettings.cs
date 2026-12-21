using System;
using System.Linq;

namespace UltimoRefugio.Config
{
    /// <summary>Precios y umbrales del blindaje y el tintado de los cristales del vehículo personal. Se ajusta aquí.</summary>
    internal static class VehicleUpgradeSettings
    {
        /// <summary>Blindaje máximo que el jugador consigue por su cuenta; el resto solo se compra en el taller.</summary>
        public const int SelfArmorMax = 30;
        /// <summary>Cuánto sube cada trabajo propio (%) y lo que tarda (s).</summary>
        public const int SelfArmorStep = 10, SelfArmorSeconds = 8;
        /// <summary>Materiales de cada trabajo propio.</summary>
        public static readonly (string Id, int Count)[] SelfArmorCost = { ("scrap", 3), ("metal_sheet", 2) };

        /// <summary>Peldaños de blindaje que vende el taller, con su precio total (se descuenta lo que el coche ya lleva).</summary>
        public static readonly (int Level, (string Id, int Count)[] Cost)[] ShopArmor =
        {
            (25, new[] { ("metal_sheet", 6), ("scrap", 10) }),
            (50, new[] { ("metal_sheet", 12), ("scrap", 20), ("car_parts", 3) }),
            (75, new[] { ("metal_sheet", 20), ("scrap", 30), ("car_parts", 6), ("engine_part", 1) }),
            (100, new[] { ("metal_sheet", 32), ("scrap", 45), ("car_parts", 10), ("engine_part", 3) }),
        };

        /// <summary>Niveles de tinte: 0 sin tinte, 1 ahumado claro, 2 oscuro, 3 negro. Coste de cada uno (se paga el nivel elegido entero).</summary>
        public static readonly (string Id, int Count)[][] TintCost =
        {
            new (string, int)[0],
            new[] { ("duct_tape", 1), ("scrap", 2) },
            new[] { ("duct_tape", 2), ("scrap", 3) },
            new[] { ("duct_tape", 3), ("scrap", 4), ("metal_sheet", 1) },
        };
        public static readonly string[] TintName = { "Sin tinte", "Ahumado claro", "Oscuro", "Negro total" };
        /// <summary>Valor de SET_VEHICLE_WINDOW_TINT de cada nivel (0 ninguno, 3 humo claro, 2 humo oscuro, 1 negro).</summary>
        public static readonly int[] TintNative = { 0, 3, 2, 1 };

        /// <summary>Porcentaje de infectados que aún golpean el coche (motor encendido) según el tinte: ninguno, claro, oscuro, negro total.</summary>
        public static readonly int[] TintHitPercent = { 100, 65, 30, 0 };

        /// <summary>Precio del peldaño <paramref name="target"/> restando el del peldaño más alto que ya se tiene.</summary>
        public static (string Id, int Count)[] ShopPrice(int current, int target)
        {
            var full = ShopArmor.First(s => s.Level == target).Cost;
            var owned = ShopArmor.LastOrDefault(s => s.Level <= current).Cost;
            if (owned == null) return full;
            return full.Select(p => (p.Id, Count: Math.Max(0, p.Count - owned.FirstOrDefault(o => o.Id == p.Id).Count)))
                .Where(p => p.Count > 0).ToArray();
        }
    }
}
