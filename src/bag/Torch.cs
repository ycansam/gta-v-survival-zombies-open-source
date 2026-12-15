using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Bag
{
    /// <summary>Con la linterna en la mano alumbra hacia donde se mira, sin tener que apuntar.</summary>
    internal static class Torch
    {
        private const int RightHand = 28422;

        public static bool IsOn(Ped ped) => !ped.IsInVehicle() && ped.Weapons.Current.Hash == WeaponHash.Flashlight;

        public static void Draw(Ped player)
        {
            if (!IsOn(player)) return;
            var hand = Function.Call<Vector3>(Hash.GET_PED_BONE_COORDS, player, RightHand, 0f, 0f, 0f);
            var look = GameplayCamera.Direction;
            // Algo por delante de la mano para que el propio cuerpo no tape el haz.
            var from = hand + look * 0.4f;
            Function.Call(Hash.DRAW_SPOT_LIGHT, from.X, from.Y, from.Z, look.X, look.Y, look.Z,
                255, 250, 230, 30f, 14f, 0f, 16f, 1f);
        }
    }
}
