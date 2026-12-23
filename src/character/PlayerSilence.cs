using GTA;
using GTA.Native;

namespace UltimoRefugio
{
    /// <summary>El personaje del jugador no grita ni se queja al recibir golpes.</summary>
    internal static class PlayerSilence
    {
        /// <summary>Cada fotograma: tras cambiar de modelo o reaparecer el ped es otro.</summary>
        public static void Apply(Ped player)
        {
            Function.Call(Hash.DISABLE_PED_PAIN_AUDIO, player, true);
            Function.Call(Hash.STOP_PED_SPEAKING, player, true);
        }
    }
}
