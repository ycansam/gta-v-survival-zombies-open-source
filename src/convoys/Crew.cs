using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Convoys
{
    /// <summary>Crea vehículos y gente de un transporte.</summary>
    internal static class Crew
    {
        /// <summary>Pide el modelo sin esperar; falso mientras no esté cargado.</summary>
        public static bool Ready(string name)
        {
            var model = new Model(name);
            if (model.IsLoaded) return true;
            model.Request();
            return false;
        }

        public static Vehicle Vehicle(string name, Vector3 position, float heading)
        {
            var vehicle = World.CreateVehicle(new Model(name), position, heading);
            if (vehicle == null || !vehicle.Exists()) return null;
            vehicle.IsPersistent = true;
            vehicle.PlaceOnGround();
            Function.Call(Hash.SET_VEHICLE_ENGINE_ON, vehicle, true, true, false);
            Function.Call(Hash.SET_VEHICLE_LIGHTS, vehicle, 2);
            Pools.AddVehicle();
            return vehicle;
        }

        public static Ped Person(string name, Vector3 position, RelationshipGroup group)
        {
            var ped = World.CreatePed(new Model(name), position);
            if (ped == null) return null;
            ped.IsPersistent = true;
            ped.RelationshipGroup = group;
            ped.BlockPermanentEvents = true;
            Function.Call(Hash.SET_PED_CAN_BE_DRAGGED_OUT, ped, false);
            Pools.AddPed();
            return ped;
        }
    }
}
