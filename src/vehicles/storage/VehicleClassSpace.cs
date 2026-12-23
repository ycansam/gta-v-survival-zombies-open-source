using GTA;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Huecos y peso máximo del maletero y del interior según la clase de vehículo (datos puros).</summary>
    internal static class VehicleClassSpace
    {
        public const int CabinSlots = 4;
        public const float CabinKg = 10f;
        public const int GloveSlots = 3, EngineSlots = 3;
        public const float GloveKg = 3f, EngineKg = 25f;

        /// <summary>Las motos y las bicis no tienen interior: solo alforjas.</summary>
        public static bool HasCabin(VehicleClass type) => type != VehicleClass.Motorcycles && type != VehicleClass.Cycles;

        public static string TrunkName(VehicleClass type) =>
            type == VehicleClass.Motorcycles || type == VehicleClass.Cycles ? "Alforjas" : "Maletero";

        public static (int Slots, float Kg) Trunk(VehicleClass type)
        {
            switch (type)
            {
                case VehicleClass.Motorcycles:
                case VehicleClass.Cycles: return (2, 8f);
                case VehicleClass.Compacts: return (6, 25f);
                case VehicleClass.Super: return (4, 15f);
                case VehicleClass.Sedans:
                case VehicleClass.Coupes:
                case VehicleClass.Sports:
                case VehicleClass.SportsClassics:
                case VehicleClass.Muscle: return (8, 35f);
                case VehicleClass.SUVs:
                case VehicleClass.OffRoad: return (12, 60f);
                case VehicleClass.Emergency: return (10, 50f);
                case VehicleClass.Service: return (12, 60f);
                case VehicleClass.Vans: return (18, 100f);
                case VehicleClass.Military: return (16, 120f);
                case VehicleClass.Commercial:
                case VehicleClass.Industrial:
                case VehicleClass.Utility: return (24, 200f);
                default: return (8, 35f);
            }
        }

        public static string ClassName(VehicleClass type)
        {
            switch (type)
            {
                case VehicleClass.Motorcycles: return "Moto";
                case VehicleClass.Cycles: return "Bici";
                case VehicleClass.Compacts: return "Compacto";
                case VehicleClass.Super: return "Deportivo";
                case VehicleClass.SUVs: return "Todoterreno";
                case VehicleClass.OffRoad: return "Campo a través";
                case VehicleClass.Emergency: return "Emergencias";
                case VehicleClass.Vans: return "Furgoneta";
                case VehicleClass.Military: return "Militar";
                case VehicleClass.Commercial:
                case VehicleClass.Industrial:
                case VehicleClass.Utility: return "Carga";
                default: return "Turismo";
            }
        }
    }
}
