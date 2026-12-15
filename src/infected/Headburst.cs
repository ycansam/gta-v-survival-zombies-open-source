using GTA;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>Un tiro o un golpe mortal en la cabeza a veces la revienta.</summary>
    internal static class Headburst
    {
        private const int HeadBone = 31086, Percent = 70;

        public static void Try(Ped ped)
        {
            if (!ped.Exists() || !ped.IsDead || Spawn.Next(0, 100) >= Percent) return;
            var bone = new OutputArgument();
            if (!Function.Call<bool>(Hash.GET_PED_LAST_DAMAGE_BONE, ped, bone) || bone.GetResult<int>() != HeadBone) return;
            Function.Call(Hash.EXPLODE_PED_HEAD, ped, (uint)WeaponHash.PumpShotgun);
        }
    }
}
