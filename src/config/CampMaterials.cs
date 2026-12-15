using System.Linq;
using GTA.Math;

namespace UltimoRefugio.Config
{
    /// <summary>De qué está hecho el cerco de cada zona: lo primero que tenían a mano.</summary>
    internal static class CampMaterials
    {
        public const string Sandbags = "prop_mb_hesco_06";
        // Muros de coches aplastados.
        private const string CarWall = "xs_prop_arena_car_wall_";
        private const string Bus = "prop_rub_buswreck_06", OldBus = "prop_rub_buswreck_01", Truck = "prop_rub_trukwreck_2",
            OldTruck = "prop_rub_trukwreck_1", CarA = "prop_rub_carwreck_2", CarB = "prop_rub_carwreck_3",
            CarC = "prop_rub_carwreck_5", CarD = "prop_rub_carwreck_7", CarE = "prop_rub_carwreck_8",
            SkipA = "prop_skip_01a", SkipB = "prop_skip_03", SkipC = "prop_skip_06a", Container = "prop_container_05a";

        /// <summary>Autobuses para la entrada de los campamentos; se usa el elegido.</summary>
        public static readonly string[] GateBuses = { "prop_rub_buswreck_06", "prop_rub_buswreck_01", "prop_rub_buswreck_03" };

        /// <summary>Verdadero: el autobús tapa el hueco y se cruza por dentro. Falso: paso entre dos.</summary>
        public static bool ThroughBus = true;

        /// <summary>Un solo modelo para lo militar; chatarra mezclada en lo demás.</summary>
        public static string[] For(Vector3 center)
        {
            var stronghold = StrongholdSettings.All.FirstOrDefault(s => s.Center.DistanceTo2D(center) < StrongholdSettings.Radius);
            if (stronghold != null)
                return stronghold.Army ? new[] { Container } : new[]
                    { CarWall + "01a", Bus, Truck, CarWall + "02a", Container, SkipA, CarWall + "03a", CarB };
            var near = OutpostSettings.All.Where(o => !o.Checkpoint).OrderBy(o => o.Position.DistanceTo2D(center)).First();
            if (near.Position.DistanceTo2D(center) > 90f) return new[] { Bus, CarA, SkipA, Truck, CarC, SkipB };
            if (near.Military) return near.Position.DistanceTo2D(center) < 5f
                ? new[] { Sandbags } : new[] { Bus, CarB, SkipA, Truck, CarC, SkipB, OldBus, CarA };
            if (near.Name.Contains("desierto")) return new[] { OldTruck, CarD, Truck, CarE, SkipC };
            if (near.Name.Contains("Paleto")) return new[] { Container, CarA, SkipA, CarE, OldTruck };
            if (near.Name.Contains("Del Perro")) return new[] { OldBus, SkipB, CarC, SkipA, Bus };
            return new[] { CarB, Bus, CarD, OldBus, CarA, SkipC };
        }
    }
}
