using System.Collections.Generic;
using static UltimoRefugio.Items.LootGroup;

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
        Armory, ClothingStore, Textile, Locker, Restaurant, Construction, Camp, CarSport,
        MilBarracks, MilArmory, MilDepot, MilOffice,
        Kitchen, Bathroom, Bedroom, Factory, CarVan,
        /// <summary>Dentro de una caja fuerte, esté donde esté.</summary>
        Strongbox,
    }

    /// <summary>Qué grupos salen en un tipo de lugar y cuánto pesa cada uno (datos puros; cada fila suma 100).</summary>
    internal static class LootProfile
    {
        private static readonly Dictionary<LootPlace, (LootGroup Group, float Weight)[]> Table =
            new Dictionary<LootPlace, (LootGroup, float)[]>
            {
                [LootPlace.Home] = new[] { (Melee, 30.5f), (CommonGun, 5f), (RareGun, 0.5f), (Food, 16f), (Drink, 10f), (Medicine, 6f), (Gear, 6f), (Scrap, 2f), (Tool, 4f), (Electronic, 3f), (Ammo, 2f), (Clothing, 7f), (Backpack, 4f), (Attachment, 2f), (Special, 2f) },
                [LootPlace.Supermarket] = new[] { (Melee, 20f), (CommonGun, 2f), (Food, 38f), (Drink, 26f), (Gear, 4f), (Scrap, 2f), (Medicine, 4f), (Clothing, 1f), (Backpack, 2f), (Ammo, 1f) },
                [LootPlace.Pharmacy] = new[] { (Melee, 10f), (CommonGun, 2f), (Medicine, 70f), (Food, 8f), (Drink, 6f), (Gear, 2f), (Backpack, 1f), (Ammo, 1f) },
                [LootPlace.Hospital] = new[] { (Melee, 12f), (CommonGun, 2f), (Medicine, 64f), (Electronic, 7f), (Clothing, 6f), (Drink, 5f), (Gear, 3f), (Backpack, 1f) },
                [LootPlace.Workshop] = new[] { (Melee, 40f), (CommonGun, 3f), (Tool, 16f), (Mechanical, 20f), (Scrap, 8f), (Building, 4f), (Fuel, 3f), (Electronic, 2f), (Ammo, 1f), (Clothing, 1f), (Attachment, 2f) },
                [LootPlace.Garage] = new[] { (Melee, 38f), (CommonGun, 5f), (Mechanical, 20f), (Fuel, 9f), (Tool, 12f), (Scrap, 5f), (Electronic, 4f), (Gear, 3f), (Ammo, 1f), (Backpack, 1f), (Attachment, 2f) },
                [LootPlace.Shop] = new[] { (Melee, 30f), (CommonGun, 6f), (Food, 9f), (Drink, 7f), (Clothing, 14f), (Gear, 8f), (Backpack, 8f), (Electronic, 8f), (Tool, 6f), (Ammo, 2f), (Attachment, 2f) },
                [LootPlace.Office] = new[] { (Melee, 23f), (CommonGun, 4f), (Electronic, 28f), (Scrap, 8f), (Drink, 12f), (Food, 10f), (Gear, 8f), (Clothing, 1f), (Backpack, 2f), (Ammo, 1f), (Special, 3f) },
                [LootPlace.Police] = new[] { (Melee, 14f), (CommonGun, 18f), (RareGun, 5f), (Ammo, 13f), (Attachment, 9f), (Clothing, 11f), (Medicine, 6f), (Gear, 12f), (Electronic, 3f), (Backpack, 2f), (Food, 3f), (Drink, 4f) },
                [LootPlace.Military] = new[] { (Melee, 9f), (CommonGun, 11f), (RareGun, 16f), (Ammo, 16f), (Attachment, 11f), (Clothing, 9f), (Medicine, 6f), (Food, 7f), (Gear, 2f), (Backpack, 4f), (Special, 3f), (Drink, 6f) },
                [LootPlace.Bunker] = new[] { (Melee, 8f), (CommonGun, 9f), (RareGun, 15f), (Ammo, 15f), (Attachment, 11f), (Clothing, 6f), (Medicine, 9f), (Special, 5f), (Food, 10f), (Backpack, 5f), (Drink, 7f) },
                [LootPlace.Station] = new[] { (Melee, 25f), (CommonGun, 4f), (Fuel, 26f), (Food, 14f), (Drink, 14f), (Mechanical, 10f), (Tool, 4f), (Electronic, 2f), (Scrap, 1f) },
                [LootPlace.Warehouse] = new[] { (Melee, 35f), (CommonGun, 4f), (Building, 11f), (Tool, 13f), (Scrap, 10f), (Mechanical, 9f), (Food, 6f), (Drink, 3f), (Fuel, 3f), (Electronic, 3f), (Ammo, 2f), (Backpack, 1f) },
                [LootPlace.Other] = new[] { (Melee, 23f), (CommonGun, 3f), (RareGun, 1f), (Food, 12f), (Drink, 9f), (Scrap, 9f), (Gear, 7f), (Tool, 7f), (Electronic, 4f), (Medicine, 5f), (Ammo, 5f), (Attachment, 2f), (Clothing, 7f), (Backpack, 3f), (Special, 0.5f), (Mechanical, 1.5f), (Fuel, 1f) },
                [LootPlace.CarCivil] = new[] { (Melee, 22f), (CommonGun, 5f), (Food, 18f), (Drink, 14f), (Clothing, 8f), (Scrap, 8f), (Gear, 9f), (Backpack, 5f), (Fuel, 3f), (Mechanical, 3f), (Electronic, 2f), (Medicine, 2f), (Ammo, 1f) },
                [LootPlace.CarAmbulance] = new[] { (Melee, 4f), (Medicine, 80f), (Clothing, 8f), (Electronic, 4f), (Gear, 3f), (Drink, 1f) },
                [LootPlace.CarPolice] = new[] { (Melee, 14f), (CommonGun, 13f), (RareGun, 5f), (Ammo, 16f), (Gear, 16f), (Medicine, 9f), (Clothing, 12f), (Electronic, 5f), (Attachment, 6f), (Backpack, 2f), (Drink, 2f) },
                [LootPlace.CarMilitary] = new[] { (Melee, 9f), (CommonGun, 7f), (RareGun, 11f), (Ammo, 19f), (Clothing, 10f), (Attachment, 11f), (Food, 11f), (Medicine, 7f), (Special, 3f), (Backpack, 5f), (Gear, 2f), (Drink, 5f) },
                [LootPlace.Truck] = new[] { (Melee, 25f), (CommonGun, 3f), (Food, 14f), (Drink, 10f), (Building, 9f), (Scrap, 10f), (Mechanical, 11f), (Fuel, 8f), (Tool, 10f) },
                [LootPlace.CarIndustrial] = new[] { (Melee, 35f), (CommonGun, 2f), (Tool, 20f), (Mechanical, 19f), (Scrap, 12f), (Building, 9f), (Fuel, 3f) },
                [LootPlace.CarTrunk] = new[] { (Melee, 30f), (CommonGun, 3f), (Mechanical, 17f), (Scrap, 10f), (Tool, 13f), (Fuel, 7f), (Electronic, 4f), (Food, 4f), (Drink, 3f), (Backpack, 5f), (Medicine, 1f), (Ammo, 1f), (Attachment, 2f) },
                [LootPlace.CarSport] = new[] { (Melee, 23f), (CommonGun, 8f), (RareGun, 3f), (Clothing, 13f), (Gear, 13f), (Drink, 10f), (Electronic, 9f), (Backpack, 7f), (Food, 6f), (Ammo, 3f), (Medicine, 2f), (Attachment, 1f), (Special, 2f) },
                [LootPlace.Infected] = new[] { (Melee, 18f), (CommonGun, 4f), (Food, 18f), (Drink, 11f), (Scrap, 18f), (Gear, 11f), (Medicine, 6f), (Tool, 4f), (Clothing, 6f), (Backpack, 3f), (Special, 0.5f), (Ammo, 0.5f) },
                [LootPlace.Soldier] = new[] { (Melee, 8f), (CommonGun, 6f), (RareGun, 4f), (Ammo, 40f), (Attachment, 13f), (Clothing, 8f), (Medicine, 7f), (Food, 6f), (Special, 2f), (Backpack, 6f) },
                [LootPlace.FireStation] = new[] { (Melee, 30f), (CommonGun, 1f), (Tool, 16f), (Medicine, 18f), (Clothing, 14f), (Drink, 9f), (Gear, 8f), (Mechanical, 4f) },
                [LootPlace.Bar] = new[] { (Melee, 38f), (CommonGun, 6f), (Drink, 28f), (Food, 15f), (Scrap, 4f), (Gear, 5f), (Medicine, 2f), (Electronic, 2f) },
                [LootPlace.Motel] = new[] { (Melee, 24f), (CommonGun, 6f), (Clothing, 17f), (Food, 16f), (Drink, 12f), (Medicine, 9f), (Gear, 6f), (Backpack, 7f), (Ammo, 1f), (Special, 2f) },
                [LootPlace.Government] = new[] { (Melee, 12f), (CommonGun, 14f), (RareGun, 4f), (Electronic, 28f), (Gear, 11f), (Scrap, 6f), (Drink, 7f), (Food, 4f), (Ammo, 9f), (Special, 2f), (Attachment, 3f) },
                [LootPlace.Abandoned] = new[] { (Melee, 35f), (CommonGun, 2f), (Scrap, 20f), (Food, 10f), (Clothing, 8f), (Drink, 7f), (Gear, 6f), (Tool, 7f), (Medicine, 3f), (Electronic, 2f) },
                [LootPlace.Armory] = new[] { (Melee, 12f), (CommonGun, 25f), (RareGun, 18f), (Ammo, 23f), (Attachment, 14f), (Clothing, 3f), (Gear, 3f), (Backpack, 2f) },
                [LootPlace.ClothingStore] = new[] { (Melee, 10f), (CommonGun, 1f), (Clothing, 68f), (Backpack, 16f), (Gear, 4f), (Drink, 1f) },
                [LootPlace.Textile] = new[] { (Melee, 22f), (CommonGun, 1f), (Clothing, 48f), (Backpack, 10f), (Scrap, 5f), (Tool, 6f), (Gear, 5f), (Drink, 3f) },
                [LootPlace.Locker] = new[] { (Melee, 15f), (CommonGun, 4f), (Clothing, 52f), (Backpack, 12f), (Gear, 8f), (Medicine, 4f), (Drink, 3f), (Ammo, 2f) },
                [LootPlace.Restaurant] = new[] { (Melee, 40f), (CommonGun, 3f), (Food, 27f), (Drink, 20f), (Gear, 4f), (Medicine, 3f), (Scrap, 2f), (Ammo, 1f) },
                [LootPlace.Construction] = new[] { (Melee, 45f), (CommonGun, 2f), (Tool, 17f), (Building, 16f), (Scrap, 9f), (Mechanical, 3f), (Gear, 3f), (Drink, 2f), (Clothing, 3f) },
                [LootPlace.Camp] = new[] { (Melee, 36f), (CommonGun, 6f), (RareGun, 2f), (Food, 13f), (Drink, 11f), (Medicine, 5f), (Gear, 8f), (Tool, 5f), (Clothing, 4f), (Backpack, 5f), (Building, 2f), (Ammo, 2f), (Attachment, 1f) },
                [LootPlace.MilBarracks] = new[] { (Melee, 18f), (CommonGun, 12f), (RareGun, 6f), (Ammo, 9f), (Attachment, 6f), (Clothing, 20f), (Medicine, 6f), (Food, 10f), (Drink, 4f), (Gear, 4f), (Backpack, 5f) },
                [LootPlace.MilArmory] = new[] { (Melee, 8f), (CommonGun, 12f), (RareGun, 30f), (Ammo, 26f), (Attachment, 18f), (Clothing, 3f), (Special, 2f), (Backpack, 1f) },
                [LootPlace.MilDepot] = new[] { (Melee, 14f), (CommonGun, 4f), (RareGun, 4f), (Mechanical, 14f), (Fuel, 9f), (Tool, 12f), (Food, 11f), (Ammo, 13f), (Medicine, 6f), (Backpack, 4f), (Building, 4f), (Drink, 5f) },
                [LootPlace.Kitchen] = new[] { (Melee, 16f), (Food, 50f), (Drink, 28f), (Medicine, 3f), (Gear, 2f), (Scrap, 1f) },
                [LootPlace.Bathroom] = new[] { (Melee, 4f), (Medicine, 74f), (Drink, 4f), (Gear, 12f), (Clothing, 6f) },
                [LootPlace.Bedroom] = new[] { (Melee, 15f), (CommonGun, 4f), (Clothing, 32f), (Backpack, 11f), (Gear, 12f), (Electronic, 8f), (Medicine, 6f), (Drink, 5f), (Ammo, 2f), (Special, 5f) },
                [LootPlace.Factory] = new[] { (Melee, 30f), (CommonGun, 1f), (Building, 20f), (Tool, 18f), (Mechanical, 14f), (Scrap, 12f), (Electronic, 3f), (Fuel, 2f) },
                [LootPlace.CarVan] = new[] { (Melee, 24f), (CommonGun, 2f), (Tool, 20f), (Building, 14f), (Mechanical, 12f), (Scrap, 10f), (Food, 8f), (Drink, 5f), (Backpack, 3f), (Fuel, 2f) },
                [LootPlace.MilOffice] = new[] { (Melee, 10f), (CommonGun, 14f), (RareGun, 3f), (Electronic, 30f), (Gear, 8f), (Drink, 6f), (Food, 5f), (Ammo, 7f), (Attachment, 6f), (Special, 5f), (Medicine, 6f) },
                [LootPlace.Strongbox] = new[] { (Special, 55f), (Ammo, 16f), (CommonGun, 14f), (Medicine, 10f), (Attachment, 5f) },
            };

        public static IReadOnlyList<(LootGroup Group, float Weight)> For(LootPlace place) => Table[place];
    }
}
