using GTA;
using GTA.Native;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Decide si un vehículo está arreglado (puede arrancar y rodar) para poder hacerlo propio.</summary>
    internal static class VehicleCondition
    {
        /// <summary>Vida mínima del motor (de 1000) para considerarlo arreglado; coincide con el suelo de «avería grave» del taller.</summary>
        public static float MinEngine = RepairNeeds.HeavyCeiling;
        /// <summary>Vida mínima del depósito (de 1000).</summary>
        public static float MinTank = 300f;
        /// <summary>Ruedas sanas necesarias en coches (las motos necesitan las dos).</summary>
        public static int MinCarTyres = 2;

        public static bool IsWorking(Vehicle vehicle, out string reason)
        {
            reason = null;
            if (!UltimoRefugio.Diagnostics.Switches.On("requisito_arreglado")) return true;
            if (vehicle == null || !vehicle.Exists()) { reason = "El vehículo ya no existe."; return false; }
            if (vehicle.IsDead || !vehicle.IsAlive) { reason = "Destruido: no tiene arreglo."; return false; }
            if (vehicle.IsOnFire) { reason = "Está en llamas."; return false; }
            // El taller marca IsDriveable = false en los destrozados y lo restaura al reparar el motor.
            if (!vehicle.IsDriveable || vehicle.EngineHealth <= MinEngine) { reason = "Motor roto: repáralo antes."; return false; }
            if (vehicle.PetrolTankHealth <= MinTank) { reason = "Depósito roto: repáralo antes."; return false; }
            bool bike = vehicle.Model.IsBike || vehicle.Model.IsBicycle;
            int[] wheels = bike ? new[] { 0, 4 } : new[] { 0, 1, 4, 5 };
            int good = 0;
            foreach (int wheel in wheels)
                if (!Function.Call<bool>(Hash.IS_VEHICLE_TYRE_BURST, vehicle, wheel, false)) good++;
            if (good < (bike ? 2 : MinCarTyres)) { reason = "Faltan ruedas: repáralo antes."; return false; }
            return true;
        }
    }
}
