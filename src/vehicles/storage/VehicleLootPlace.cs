using GTA;
using UltimoRefugio.Items;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Qué perfil de botín corresponde a un vehículo según lo que es.</summary>
    internal static class VehicleLootPlace
    {
        public static LootPlace Of(Vehicle vehicle)
        {
            string name = vehicle.DisplayName.ToLowerInvariant();
            if (name.Contains("ambulan")) return LootPlace.CarAmbulance;
            if (name.Contains("firetruk")) return LootPlace.FireStation;
            if (vehicle.Model.IsTrain) return LootPlace.Truck;
            switch (vehicle.ClassType)
            {
                case VehicleClass.Emergency: return LootPlace.CarPolice;
                case VehicleClass.Military: return LootPlace.CarMilitary;
                case VehicleClass.Vans: return LootPlace.CarVan;
                case VehicleClass.Commercial: return LootPlace.Truck;
                case VehicleClass.Industrial:
                case VehicleClass.Utility: return LootPlace.CarIndustrial;
                case VehicleClass.Sports:
                case VehicleClass.Super:
                case VehicleClass.SportsClassics: return LootPlace.CarSport;
                default: return LootPlace.CarCivil;
            }
        }
    }
}
