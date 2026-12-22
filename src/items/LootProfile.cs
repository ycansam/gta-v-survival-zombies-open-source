using System.Collections.Generic;
using static UltimoRefugio.Items.ItemCategory;

namespace UltimoRefugio.Items
{
    internal enum LootPlace
    {
        Home, Supermarket, Pharmacy, Hospital, Workshop, Garage, Shop, Office,
        Police, Military, Bunker, Station,
        Warehouse, Other,
        CarCivil, CarAmbulance, CarPolice, CarMilitary, Truck, CarIndustrial,
        Infected, Soldier, CarTrunk,
        FireStation, Bar, Motel, Government, Abandoned,
    }

    /// <summary>Qué categorías salen en un tipo de lugar y cuánto pesa cada una (datos puros).</summary>
    internal static class LootProfile
    {
        private static readonly Dictionary<LootPlace, (ItemCategory Category, float Weight)[]> Table =
            new Dictionary<LootPlace, (ItemCategory, float)[]>
            {
                [LootPlace.Home] = new[] { (Food, 30f), (Drink, 20f), (Medicine, 10f), (Clothing, 15f), (Gear, 10f), (Scrap, 10f), (Backpack, 12f) },
                [LootPlace.Supermarket] = new[] { (Food, 50f), (Drink, 40f), (Gear, 5f), (Scrap, 5f) },
                [LootPlace.Warehouse] = new[] { (Building, 20f), (Tool, 20f), (Scrap, 20f), (Mechanical, 15f), (Food, 10f), (Drink, 5f), (Fuel, 5f), (Electronic, 5f) },
                [LootPlace.Other] = new[] { (Food, 15f), (Drink, 10f), (Scrap, 20f), (Gear, 15f), (Tool, 10f), (Electronic, 10f), (Clothing, 10f), (Medicine, 5f), (Backpack, 5f) },
                [LootPlace.Pharmacy] = new[] { (Medicine, 85f), (Food, 10f), (Drink, 5f) },
                [LootPlace.Hospital] = new[] { (Medicine, 80f), (Electronic, 8f), (Clothing, 7f), (Drink, 5f) },
                [LootPlace.Workshop] = new[] { (Tool, 25f), (Mechanical, 35f), (Scrap, 25f), (Building, 10f), (Fuel, 5f) },
                [LootPlace.Garage] = new[] { (Mechanical, 40f), (Fuel, 20f), (Tool, 20f), (Scrap, 20f), (Electronic, 8f) },
                [LootPlace.Shop] = new[] { (Food, 15f), (Drink, 10f), (Clothing, 20f), (Gear, 15f), (Backpack, 22f), (Electronic, 15f), (Tool, 15f) },
                [LootPlace.Office] = new[] { (Electronic, 40f), (Scrap, 20f), (Drink, 15f), (Food, 10f), (Gear, 15f) },
                [LootPlace.Police] = new[] { (Ammo, 30f), (Weapon, 15f), (Attachment, 10f), (Clothing, 15f), (Medicine, 15f), (Gear, 15f), (Backpack, 8f) },
                [LootPlace.Military] = new[] { (Ammo, 30f), (Weapon, 20f), (Attachment, 15f), (Clothing, 15f), (Medicine, 10f), (Special, 5f), (Food, 5f), (Backpack, 10f) },
                [LootPlace.Bunker] = new[] { (Ammo, 25f), (Weapon, 15f), (Attachment, 15f), (Clothing, 10f), (Medicine, 10f), (Special, 10f), (Food, 10f), (Backpack, 10f) },
                [LootPlace.Station] = new[] { (Fuel, 45f), (Food, 20f), (Drink, 20f), (Mechanical, 20f), (Tool, 5f), (Electronic, 5f) },
                [LootPlace.Infected] = new[] { (Food, 20f), (Drink, 12f), (Scrap, 25f), (Gear, 15f), (Medicine, 8f), (Tool, 8f), (Clothing, 10f), (Backpack, 6f), (Special, 0.5f) },
                [LootPlace.Soldier] = new[] { (Ammo, 40f), (Weapon, 15f), (Attachment, 12f), (Clothing, 12f), (Medicine, 8f), (Food, 8f), (Special, 5f), (Backpack, 10f) },
                [LootPlace.CarCivil] = new[] { (Food, 25f), (Drink, 20f), (Clothing, 15f), (Scrap, 15f), (Gear, 15f), (Backpack, 12f), (Fuel, 5f), (Mechanical, 6f), (Electronic, 4f) },
                [LootPlace.CarAmbulance] = new[] { (Medicine, 85f), (Clothing, 10f), (Electronic, 5f) },
                [LootPlace.CarPolice] = new[] { (Ammo, 35f), (Weapon, 10f), (Clothing, 20f), (Gear, 20f), (Medicine, 15f), (Backpack, 6f) },
                [LootPlace.CarMilitary] = new[] { (Ammo, 35f), (Weapon, 15f), (Clothing, 15f), (Attachment, 10f), (Food, 15f), (Special, 5f), (Medicine, 5f), (Backpack, 8f) },
                [LootPlace.Truck] = new[] { (Food, 20f), (Drink, 15f), (Building, 15f), (Scrap, 15f), (Mechanical, 15f), (Fuel, 10f), (Tool, 10f) },
                [LootPlace.CarTrunk] = new[] { (Mechanical, 30f), (Scrap, 20f), (Tool, 15f), (Fuel, 10f), (Electronic, 8f), (Food, 7f), (Drink, 5f), (Backpack, 10f) },
                [LootPlace.FireStation] = new[] { (Tool, 25f), (Medicine, 25f), (Clothing, 20f), (Drink, 15f), (Gear, 10f), (Mechanical, 5f) },
                [LootPlace.Bar] = new[] { (Drink, 45f), (Food, 25f), (Scrap, 10f), (Gear, 10f), (Medicine, 5f), (Electronic, 5f) },
                [LootPlace.Motel] = new[] { (Clothing, 25f), (Food, 25f), (Drink, 15f), (Medicine, 15f), (Gear, 10f), (Backpack, 10f) },
                [LootPlace.Government] = new[] { (Electronic, 35f), (Gear, 15f), (Scrap, 10f), (Drink, 10f), (Weapon, 8f), (Ammo, 8f), (Food, 5f), (Special, 2f) },
                [LootPlace.Abandoned] = new[] { (Scrap, 30f), (Food, 15f), (Clothing, 15f), (Drink, 10f), (Gear, 10f), (Tool, 10f), (Medicine, 5f), (Electronic, 5f) },
                [LootPlace.CarIndustrial] = new[] { (Tool, 30f), (Mechanical, 30f), (Scrap, 20f), (Building, 15f), (Fuel, 5f) },
            };

        public static IReadOnlyList<(ItemCategory Category, float Weight)> For(LootPlace place) => Table[place];
    }
}
