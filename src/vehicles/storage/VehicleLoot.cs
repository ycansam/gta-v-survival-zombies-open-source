using System;
using UltimoRefugio.Items;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Contenido de un compartimento: a veces nada, a veces ya rebuscado.</summary>
    internal static class VehicleLoot
    {
        private const double EmptyShare = 0.3, PartialShare = 0.25;
        private const float Quality = 0.2f;

        public static void Fill(SlotInventory box, VehicleZone zone, LootPlace place, Random random)
        {
            double fate = random.NextDouble();
            double empty = EmptyShare * Config.LootTuning.Get("vacios");
            if (fate < empty) return;
            var roller = new LootRoller(random.NextDouble);
            int rolls = zone == VehicleZone.Trunk ? random.Next(2, 6) : zone == VehicleZone.Engine ? random.Next(1, 3) : random.Next(1, 4);
            if (fate < empty + PartialShare) rolls = Math.Max(1, rolls / 2);
            rolls = (int)Math.Round(Config.LootTuning.Rolls(rolls) * Config.LootTuning.Get("vehiculos"));
            for (int i = 0; i < rolls; i++)
                if (Roll(roller, zone, place) is ItemStack stack) box.TryAdd(stack);
        }

        private static ItemStack Roll(LootRoller roller, VehicleZone zone, LootPlace place)
        {
            switch (zone)
            {
                case VehicleZone.Trunk: return roller.Roll(place == LootPlace.CarCivil ? LootPlace.CarTrunk : place, Quality);
                case VehicleZone.Glovebox: return roller.Roll(place, CompartmentRules.Glovebox, Quality);
                case VehicleZone.RearSeats: return roller.Roll(place, CompartmentRules.RearSeats, Quality);
                case VehicleZone.Engine:
                    var part = roller.RollGroup(place, LootGroup.Mechanical, Quality);
                    return part != null && CompartmentRules.UnderHood(part.Def) ? part : null;
                default:
                    var seat = roller.Roll(place, CompartmentRules.FrontSeats, Quality);
                    return seat != null && CompartmentRules.OnSeat(seat.Def) ? seat : null;
            }
        }
    }
}
