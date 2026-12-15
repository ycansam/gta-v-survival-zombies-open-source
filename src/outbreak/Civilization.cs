using GTA;
using GTA.Native;

namespace UltimoRefugio.Scenario
{
    /// <summary>Sin civiles, conductores, policía ni servicios de emergencia.</summary>
    internal sealed class Civilization
    {
        private const float SweepRadius = 250f;
        private const int DispatchServices = 15;

        public void ApplyEveryFrame(int stars)
        {
            Function.Call(Hash.SET_VEHICLE_DENSITY_MULTIPLIER_THIS_FRAME, 0f);
            Function.Call(Hash.SET_RANDOM_VEHICLE_DENSITY_MULTIPLIER_THIS_FRAME, 0f);
            Function.Call(Hash.SET_PARKED_VEHICLE_DENSITY_MULTIPLIER_THIS_FRAME, 0f);
            Function.Call(Hash.SET_ALL_LOW_PRIORITY_VEHICLE_GENERATORS_ACTIVE, false);
            Function.Call(Hash.SET_PED_DENSITY_MULTIPLIER_THIS_FRAME, 0f);
            Function.Call(Hash.SET_SCENARIO_PED_DENSITY_MULTIPLIER_THIS_FRAME, 0f, 0f);
            // Las estrellas solo las pone el ejército; no hay policía que acuda.
            if (Game.Player.WantedLevel != stars) Game.Player.WantedLevel = stars;
        }

        public void Sweep(Ped player)
        {
            SetServices(false);
            Function.Call(Hash.DELETE_ALL_TRAINS);
            foreach (var vehicle in World.GetNearbyVehicles(player, SweepRadius))
            {
                if (vehicle.IsPersistent || vehicle == player.CurrentVehicle) continue;
                var driver = vehicle.Driver;
                if (driver == null || !driver.Exists() || driver.IsPlayer || driver.IsPersistent) continue;
                driver.Delete();
                vehicle.Delete();
            }
        }

        public void Restore()
        {
            Function.Call(Hash.SET_ALL_LOW_PRIORITY_VEHICLE_GENERATORS_ACTIVE, true);
            SetServices(true);
        }

        private static void SetServices(bool enabled)
        {
            for (int service = 1; service <= DispatchServices; service++)
                Function.Call(Hash.ENABLE_DISPATCH_SERVICE, service, enabled);
            Function.Call(Hash.SET_CREATE_RANDOM_COPS, enabled);
            Function.Call(Hash.SET_RANDOM_TRAINS, enabled);
            Function.Call(Hash.SET_RANDOM_BOATS, enabled);
            Function.Call(Hash.SET_GARBAGE_TRUCKS, enabled);
        }
    }
}
