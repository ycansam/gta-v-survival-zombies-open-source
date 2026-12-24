using System.Collections.Generic;
using System.Linq;
using static UltimoRefugio.Items.LootPlace;

namespace UltimoRefugio.Items
{
    /// <summary>
    /// Cuánto pesa cada objeto en cada lugar frente a los demás de su grupo (datos puros; 1 si no se nombra, 0 lo quita).
    /// Es lo que hace que dos lugares con los mismos grupos no den siempre lo mismo.
    /// </summary>
    internal static class ItemAffinity
    {
        private static readonly Dictionary<LootPlace, Dictionary<string, float>> Table = new Dictionary<LootPlace, Dictionary<string, float>>();

        static ItemAffinity()
        {
            // Comida y bebida
            Set("water_bottle:1.6 soda:0.8 food_can:1.5 food_bar:0.7", Home, Kitchen, Bedroom);
            Set("water_bottle:0.6 soda:2.5 snack:3 food_can:0.3 food_bar:0.5", Bar);
            Set("soda:2.5 snack:2.5 food_bar:1.5 food_can:0.4", Station);
            Set("soda:2 snack:0.5 food_can:1.5 food_bar:0.3", Restaurant);
            Set("soda:1.3 food_can:1.3 snack:1.2 food_bar:0.8", Supermarket, Shop);
            Set("water_bottle:4 soda:0.3 snack:0.6 food_bar:1.5", Hospital, Pharmacy, Bathroom, CarAmbulance, FireStation);
            Set("soda:1.3 snack:2.5 food_bar:1.5 food_can:0.5", Office, Government, Police, CarPolice, Locker);
            Set("soda:0 water_bottle:2 food_meal:3 food_can:1.5", Military, Bunker, Soldier, CarMilitary, MilBarracks, MilArmory, MilDepot, MilOffice);
            Set("water_bottle:2 food_can:2.5 snack:0.4", Camp, Abandoned, Warehouse);
            Set("soda:1.8 food_bar:2.5 food_can:0.4", CarSport, Motel);
            Set("soda:1.4 snack:1.8", CarCivil, CarTrunk, Truck, CarVan, LootPlace.Infected);

            // Lo de valor: en casa y, sobre todo, bajo llave
            Add("jewels:6 watch:3 figurine:2", Home, Bedroom);
            Add("jewels:8 watch:3 figurine:3 car_key:0.15 antibiotics:4 painkillers:0.3", Strongbox);

            // Cuerpo a cuerpo y herramientas
            Add("wpn_knife:2 wpn_golfclub:0.4 wpn_hammer:1.2 wpn_candycane:1", Home);
            Add("wpn_knife:3 wpn_bottle:0.7", Kitchen, Restaurant);
            Add("wpn_bottle:2.5 wpn_poolcue:2", Bar);
            Add("wpn_bat:3 wpn_golfclub:1.5", Bedroom);
            Add("wpn_wrench:2.5 wpn_hammer:1.5 wpn_bat:0.2 tools:2 gun_kit:0.5", Workshop);
            Add("wpn_wrench:2 wpn_crowbar:1.8 wpn_machete:0.3", Garage, CarTrunk, CarIndustrial);
            Add("wpn_crowbar:2.5 wpn_hatchet:0.5", Warehouse, CarVan, Truck);
            Add("wpn_hammer:3 wpn_hatchet:0.6 tools:2", Construction, Factory);
            Add("wpn_machete:2.5 wpn_hatchet:2 wpn_bottle:0.4", Camp);
            Add("wpn_hatchet:3 wpn_crowbar:1.5 medkit:2.5", FireStation);
            Add("duct_tape:3 tools:0.5 gun_parts:0.3", Home, CarCivil, CarTrunk, Shop);
            Add("gun_kit:3 gun_parts:3", Armory, MilArmory, Military);

            // Policía: la porra y las esposas por delante del cuchillo
            Add("wpn_nightstick:5 wpn_knife:0.15 handcuffs:3 cloth_armor:4 flashlight:1.5", Police, CarPolice, Government, Armory);

            // Lo demás
            Add("engine_oil:3 car_parts:0.6", Station);
            Add("tyre:1.8 car_parts:1.5", CarTrunk, Garage);
            Add("batteries:3 wires:0.7", Home, Bedroom, CarCivil);
            Add("circuits:2 radio:2", Government, MilOffice);
            Add("metal_sheet:2.5 bolts:1.5", Factory, Workshop);
            Add("lighter:3 flashlight:0.6", Bar, Motel, LootPlace.Infected);
            Add("flashlight:2", CarCivil, CarTrunk, Warehouse, Camp);
            Add("painkillers:2.5", Bathroom, Bedroom, Office, Home);
            Add("cloth_shirt:1.8 cloth_shorts:1.5 cloth_boots:0.4", Bedroom, Motel);
            Add("cloth_boots:2.5 cloth_shorts:0.3 cloth_jacket:1.5", Locker, Camp, Warehouse);
        }

        public static float Factor(LootPlace place, string id) =>
            Table.TryGetValue(place, out var items) && items.TryGetValue(id, out float factor) ? factor : 1f;

        private static void Set(string entries, params LootPlace[] places) => Add(entries, places);

        private static void Add(string entries, params LootPlace[] places)
        {
            var pairs = entries.Split(' ').Select(e => e.Split(':'))
                .Select(p => (Id: p[0], Factor: float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture))).ToList();
            foreach (var place in places)
            {
                if (!Table.TryGetValue(place, out var items)) Table[place] = items = new Dictionary<string, float>();
                foreach (var pair in pairs) items[pair.Id] = pair.Factor;
            }
        }
    }
}
