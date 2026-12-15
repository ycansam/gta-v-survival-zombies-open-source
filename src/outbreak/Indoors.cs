using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Scenario
{
    internal static class Indoors
    {
        public static bool Is(Entity entity) => Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, entity) != 0;

        public static int At(Vector3 point) => Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, point.X, point.Y, point.Z);
    }
}
