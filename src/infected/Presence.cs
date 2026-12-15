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
            if (ped.IsInVehicle()) return ped.CurrentVehicle.IsEngineRunning ? 30f : 4f;
            if (Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, ped)) return 0.8f;
            return ped.IsSprinting ? 18f : ped.IsRunning ? 12f : ped.IsWalking ? 2.5f : 1f;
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
