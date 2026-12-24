using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Containers;
using UltimoRefugio.Items;

namespace LootSim
{
    /// <summary>Con qué frecuencia sale bebida y gasolina de verdad (tirando el sorteo real).</summary>
    internal static class LiquidChecks
    {
        private const int Rolls = 20000;

        public static void Run(ICollection<string> failures)
        {
            var random = new Random(7);
            var roller = new LootRoller(random.NextDouble);
            float Share(Func<ItemStack> roll, LootGroup group)
            {
                int hits = 0;
                for (int i = 0; i < Rolls; i++) if (roll()?.Def.Group == group) hits++;
                return 100f * hits / Rolls;
            }
            void Line(string name, Func<ItemStack> roll, float minDrink)
            {
                float drink = Share(roll, LootGroup.Drink), fuel = Share(roll, LootGroup.Fuel);
                Console.WriteLine($"líquidos {name,-22} bebida {drink,5:0.0} %  gasolina {fuel,5:0.0} %");
                if (drink < minDrink) failures.Add($"líquidos: poca bebida en {name} ({drink:0.0} %)");
            }
            Func<ItemStack> Furniture(LootPlace place, ContainerKind kind) => () => roller.Roll(place, ContainerProfile.Of(kind).Factor, 0.2f);

            Line("casa", () => roller.Roll(LootPlace.Home, 0.2f), 18f);
            Line("oficina", () => roller.Roll(LootPlace.Office, 0.2f), 18f);
            Line("infectado", () => roller.Roll(LootPlace.Infected, 0.1f), 18f);
            Line("suelo exterior", () => roller.Roll(LootPlace.Other, 0.2f), 5f);
            Line("maletero", () => roller.Roll(LootPlace.CarTrunk, 0.2f), 5f);
            Line("guantera", () => roller.Roll(LootPlace.CarCivil, CompartmentRules.Glovebox, 0.2f), 5f);
            Line("asientos traseros", () => roller.Roll(LootPlace.CarCivil, CompartmentRules.RearSeats, 0.2f), 15f);
            Line("nevera de casa", Furniture(LootPlace.Kitchen, ContainerKind.Fridge), 45f);
            Line("gasolinera", () => roller.Roll(LootPlace.Station, 0.2f), 25f);
        }
    }
}
