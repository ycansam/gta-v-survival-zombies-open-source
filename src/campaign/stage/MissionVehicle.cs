using GTA;
using GTA.Native;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>Los vehículos de la misión no se rompen: ni golpes, ni fuego, ni ruedas, ni motor.</summary>
    internal static class MissionVehicle
    {
        public static void Protect(Vehicle vehicle)
        {
            vehicle.IsInvincible = true;
            vehicle.CanBeVisiblyDamaged = false;
            vehicle.CanTiresBurst = false;
            vehicle.CanWheelsBreak = false;
            Function.Call(Hash.SET_ENTITY_PROOFS, vehicle, true, true, true, true, true, true, true, true);
            Function.Call(Hash.SET_VEHICLE_STRONG, vehicle, true);
            Function.Call(Hash.SET_VEHICLE_EXPLODES_ON_HIGH_EXPLOSION_DAMAGE, vehicle, false);
        }

        private const float UsableEngine = 400f, UsableFuel = 25f;

        /// <summary>Solo lo imprescindible para que arranque y llegue; el resto se queda como estaba.</summary>
        public static void KeepUsable(Vehicle vehicle, Vehicles.Fuel fuel)
        {
            if (vehicle.EngineHealth < UsableEngine) vehicle.EngineHealth = UsableEngine;
            if ((fuel.Known(vehicle) ?? 0f) < UsableFuel) fuel.Set(vehicle, UsableFuel);
        }

        // Los atropellos y el agua pueden dañar el motor pese a lo anterior.
        public static void Heal(Vehicle vehicle)
        {
            vehicle.EngineHealth = 1000f;
            vehicle.PetrolTankHealth = 1000f;
            vehicle.BodyHealth = 1000f;
        }
    }
}
