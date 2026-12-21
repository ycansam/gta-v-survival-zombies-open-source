using GTA;
using GTA.Native;

namespace UltimoRefugio.Vehicles
{
    /// <summary>
    /// Aspecto del blindaje con piezas de tuning del propio vehículo (ranura 16 de blindaje y piezas de carrocería según el nivel).
    /// No usa objetos adjuntos: acoplarlos a puertas y capó con física es poco fiable y gasta presupuesto de objetos.
    /// </summary>
    internal static class ArmorVisuals
    {
        private const int ArmorSlot = 16;
        // (ranura, nivel mínimo): 1 paragolpes delantero, 6 parrilla, 5 jaula, 7 capó, 8 aletas, 2 paragolpes trasero.
        private static readonly (int Slot, int From)[] Parts = { (1, 25), (6, 50), (5, 50), (7, 75), (8, 75), (2, 100) };

        public static void Apply(Vehicle vehicle, int level)
        {
            Function.Call(Hash.SET_VEHICLE_MOD_KIT, vehicle, 0);
            int count = Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, vehicle, ArmorSlot);
            if (count > 0)
            {
                int index = level <= 0 ? -1 : System.Math.Min(count - 1, (level * count + 99) / 100 - 1);
                Function.Call(Hash.SET_VEHICLE_MOD, vehicle, ArmorSlot, index, false);
            }
            foreach (var (slot, from) in Parts)
            {
                int n = Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, vehicle, slot);
                if (n > 0) Function.Call(Hash.SET_VEHICLE_MOD, vehicle, slot, level >= from ? n - 1 : -1, false);
            }
        }
    }
}
