using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Events
{
    /// <summary>Partículas sueltas del nido (assets «core» del juego; si falta el efecto, no pasa nada).</summary>
    internal static class NestFx
    {
        public const string BurstEffect = "bul_flesh", SmokeEffect = "exp_grd_bzgas_smoke";

        public static void Burst(string effect, Vector3 at, float scale)
        {
            Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core");
            if (!Function.Call<bool>(Hash.HAS_NAMED_PTFX_ASSET_LOADED, "core")) return;
            Function.Call(Hash.USE_PARTICLE_FX_ASSET, "core");
            Function.Call<bool>(Hash.START_PARTICLE_FX_NON_LOOPED_AT_COORD, effect, at.X, at.Y, at.Z, 0f, 0f, 0f, scale, false, false, false);
        }
    }
}
