using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Decor
{
    /// <summary>Alarga las sombras en cascada; lo lejano (árboles, escombros) proyecta sombra y se funde con la distancia.</summary>
    internal static class ShadowReach
    {
        public static void Apply()
        {
            Function.Call(Hash.CASCADE_SHADOWS_SET_CASCADE_BOUNDS_SCALE, DecorSettings.ShadowReach);
            Function.Call(Hash.CASCADE_SHADOWS_ENABLE_ENTITY_TRACKER, true);
            Function.Call(Hash.CASCADE_SHADOWS_SET_ENTITY_TRACKER_SCALE, DecorSettings.ShadowReach);
        }
    }
}
