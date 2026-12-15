using GTA;
using GTA.Native;

namespace UltimoRefugio.Survivors
{
    /// <summary>Guardia de puesto fijo: mira, apunta y dispara sin moverse de donde está.</summary>
    internal static class Stationed
    {
        private const float Room = 1.5f;

        public static void Hold(Ped ped)
        {
            var at = ped.Position;
            Function.Call(Hash.SET_PED_SPHERE_DEFENSIVE_AREA, ped, at.X, at.Y, at.Z, Room, false, false);
            Function.Call(Hash.SET_PED_COMBAT_MOVEMENT, ped, 0);
            ped.Task.GuardCurrentPosition();
        }
    }
}
