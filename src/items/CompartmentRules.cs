using static UltimoRefugio.Items.LootGroup;

namespace UltimoRefugio.Items
{
    /// <summary>Qué cabe en cada hueco de un vehículo, por grupo (datos puros). El maletero no filtra.</summary>
    internal static class CompartmentRules
    {
        /// <summary>Cosas pequeñas: nada de ropa ni de bultos.</summary>
        public static float Glovebox(LootGroup group)
        {
            switch (group)
            {
                case Gear: return 4f;
                case Electronic: case Medicine: case Ammo: case Special: return 2f;
                case CommonGun: case Drink: case Food: return 0.5f;
                default: return 0f;
            }
        }

        public static float FrontSeats(LootGroup group) => group == Building || group == Mechanical || group == Fuel ? 0f : 1f;

        public static float RearSeats(LootGroup group)
        {
            switch (group)
            {
                case Clothing: return 2f;
                case LootGroup.Backpack: case Drink: case Food: case Gear: return 1.5f;
                case Medicine: case Ammo: case Special: return 1f;
                case Melee: case CommonGun: return 0.4f;
                default: return 0f;
            }
        }

        /// <summary>En un asiento no viajan bultos pesados.</summary>
        public static bool OnSeat(ItemDef def) => def.Weight < 2f;

        /// <summary>En el hueco del motor no hay ruedas de repuesto.</summary>
        public static bool UnderHood(ItemDef def) => def.Id != "tyre";
    }
}
