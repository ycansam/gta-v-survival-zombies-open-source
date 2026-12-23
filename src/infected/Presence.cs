using GTA;
using GTA.Native;
using UltimoRefugio.Bag;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Infected
{
    /// <summary>Cuánto se hace notar alguien según cómo se mueve y lo que lleva encendido.</summary>
    internal static class Presence
    {
        /// <summary>A esta distancia te notan aunque no te vean.</summary>
        public static float StepRadius(Ped ped)
        {
            if (ped.IsInVehicle()) return ped.CurrentVehicle.IsEngineRunning ? System.Math.Min(125f, 10f + ped.CurrentVehicle.Speed * 3.75f) * UltimoRefugio.Config.NoiseSettings.VehicleEngineNoiseScale : 0f;
            // Parado no se hace ruido.
            if (ped.Speed < 0.2f) return 0f;
            if (Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, ped)) return 1f;
            return ped.IsSprinting ? 14f : ped.IsRunning ? 8f : ped.IsWalking ? 2.2f : 0f;
        }

        /// <summary>A esta distancia te notan sin verte (distinto del ruido que haces, que atrae desde más lejos).</summary>
        public static float NoticeRadius(Ped ped)
        {
            if (ped.IsInVehicle()) return ped.CurrentVehicle.IsEngineRunning ? 22f : 3f;
            if (Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, ped)) return 0.6f;
            return ped.IsSprinting ? 13f : ped.IsRunning ? 9f : ped.IsWalking ? 1.8f : 0.7f;
        }

        /// <summary>Cuánto alcanza la vista para encontrarlo.</summary>
        public static float SightFactor(Ped ped)
        {
            if (ped.IsInVehicle()) return ped.CurrentVehicle.IsEngineRunning ? 1.3f : 0.6f;
            float factor = Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, ped) ? 0.3f
                : ped.IsSprinting || ped.IsRunning ? 1.4f : ped.IsWalking ? 0.75f : 1f;
            bool indoors = Indoors.Is(ped), torch = Torch.IsOn(ped);
            // A oscuras cuesta verte; con la linterna encendida, te delatas.
            if (torch && (indoors || Night.Is)) return factor * 1.5f;
            return indoors ? factor * 0.4f : factor;
        }
    }
}
