using GTA;
using GTA.Native;

namespace UltimoRefugio.Companion
{
    /// <summary>Silencia al perro mientras viaja en el coche (sin ladridos, gruñidos ni quejidos) y lo restaura al bajar.</summary>
    internal static class DogVoice
    {
        public static void Mute(Ped dog)
        {
            Function.Call(Hash.STOP_CURRENT_PLAYING_AMBIENT_SPEECH, dog);
            Function.Call(Hash.STOP_PED_SPEAKING, dog, true);
            Function.Call(Hash.DISABLE_PED_PAIN_AUDIO, dog, true);
            Function.Call(Hash.SET_PED_CAN_PLAY_AMBIENT_ANIMS, dog, false);
        }

        public static void Restore(Ped dog)
        {
            Function.Call(Hash.STOP_PED_SPEAKING, dog, false);
            Function.Call(Hash.DISABLE_PED_PAIN_AUDIO, dog, false);
            Function.Call(Hash.SET_PED_CAN_PLAY_AMBIENT_ANIMS, dog, true);
        }
    }
}
