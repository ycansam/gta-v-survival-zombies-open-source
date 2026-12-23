namespace UltimoRefugio.Items
{
    internal enum ZoneKind { Residential, Commercial, Industrial, Military, Medical, Luxury, Road, Rural }

    /// <summary>Cuánto y cómo de bueno deja cada tipo de zona, y qué lugares salen en ella (datos puros).</summary>
    internal static class ZoneProfile
    {
        public static float Density(ZoneKind zone)
        {
            switch (zone)
            {
                case ZoneKind.Commercial: return 1.3f;
                case ZoneKind.Residential: return 1.1f;
                case ZoneKind.Industrial:
                case ZoneKind.Military:
                case ZoneKind.Medical: return 1.2f;
                case ZoneKind.Rural: return 0.7f;
                default: return 1f;
            }
        }

        public static float Quality(ZoneKind zone) =>
            zone == ZoneKind.Military ? 0.9f : zone == ZoneKind.Luxury || zone == ZoneKind.Medical ? 0.5f : 0.2f;

        public static LootPlace[] Places(ZoneKind zone)
        {
            switch (zone)
            {
                case ZoneKind.Military: return new[] { LootPlace.Military, LootPlace.Military, LootPlace.MilBarracks, LootPlace.MilDepot, LootPlace.MilOffice, LootPlace.MilArmory };
                case ZoneKind.Medical: return new[] { LootPlace.Pharmacy, LootPlace.Pharmacy, LootPlace.Hospital, LootPlace.CarAmbulance, LootPlace.Office };
                case ZoneKind.Luxury: return new[] { LootPlace.Home, LootPlace.Bedroom, LootPlace.ClothingStore, LootPlace.CarSport, LootPlace.CarSport };
                case ZoneKind.Industrial: return new[] { LootPlace.Workshop, LootPlace.Garage, LootPlace.Truck, LootPlace.Warehouse, LootPlace.Factory, LootPlace.CarIndustrial, LootPlace.CarVan, LootPlace.Construction };
                case ZoneKind.Commercial: return new[] { LootPlace.Office, LootPlace.Shop, LootPlace.Supermarket, LootPlace.Pharmacy, LootPlace.Station, LootPlace.CarCivil, LootPlace.Other, LootPlace.Restaurant, LootPlace.ClothingStore };
                case ZoneKind.Residential: return new[] { LootPlace.Home, LootPlace.Home, LootPlace.Home, LootPlace.Garage, LootPlace.Shop, LootPlace.CarCivil, LootPlace.CarTrunk };
                case ZoneKind.Road: return new[] { LootPlace.CarCivil, LootPlace.CarTrunk, LootPlace.Truck, LootPlace.Station, LootPlace.CarCivil, LootPlace.Other };
                default: return new[] { LootPlace.Other, LootPlace.Home, LootPlace.CarTrunk, LootPlace.Workshop, LootPlace.Warehouse, LootPlace.Camp };
            }
        }
    }
}
