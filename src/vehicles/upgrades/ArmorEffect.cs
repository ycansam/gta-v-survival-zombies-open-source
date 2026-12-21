using GTA;
using GTA.Native;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Lo que hace el blindaje en el juego: a 100 % el vehículo es indestructible; por debajo se reduce el daño aparte (VehicleDamage y ArmorGuard).</summary>
    internal static class ArmorEffect
    {
        public static void Apply(Vehicle vehicle, int level)
        {
            bool full = level >= 100;
            Function.Call(Hash.SET_ENTITY_INVINCIBLE, vehicle, full);
            Function.Call(Hash.SET_ENTITY_PROOFS, vehicle, full, full, full, full, full, full, full, full);
            Function.Call(Hash.SET_VEHICLE_STRONG, vehicle, full);
            Function.Call(Hash.SET_VEHICLE_HAS_STRONG_AXLES, vehicle, full);
            Function.Call(Hash.SET_VEHICLE_TYRES_CAN_BURST, vehicle, !full);
            Function.Call(Hash.SET_VEHICLE_WHEELS_CAN_BREAK, vehicle, !full);
            Function.Call(Hash.SET_VEHICLE_CAN_BREAK, vehicle, !full);
            Function.Call(Hash.SET_VEHICLE_ENGINE_CAN_DEGRADE, vehicle, !full);
            Function.Call(Hash.SET_DONT_PROCESS_VEHICLE_GLASS, vehicle, full);
            if (full)
            {
                // Lo que ya tuviera roto no se arregla: solo no empeora. Se apaga un incendio en marcha.
                Function.Call(Hash.STOP_ENTITY_FIRE, vehicle);
            }
        }
    }
}
