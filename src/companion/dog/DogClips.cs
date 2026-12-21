using GTA;
using GTA.Native;

namespace UltimoRefugio.Companion
{
    /// <summary>Envoltorio de las llamadas de animación del perro.</summary>
    internal static class DogClips
    {
        public static void Request(string dict) => Function.Call(Hash.REQUEST_ANIM_DICT, dict);

        public static bool Loaded(string dict) => Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict);

        public static bool Exists(string dict) => Function.Call<bool>(Hash.DOES_ANIM_DICT_EXIST, dict);

        public static bool Playing(Ped dog, string dict, string clip) =>
            Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, dog, dict, clip, 3);

        /// <summary>Duración del clip en ms (el diccionario debe estar cargado).</summary>
        public static int Length(string dict, string clip) =>
            (int)(Function.Call<float>(Hash.GET_ANIM_DURATION, dict, clip) * 1000f);

        public static void Play(Ped dog, string dict, string clip, int ms, bool loop) =>
            Function.Call(Hash.TASK_PLAY_ANIM, dog, dict, clip, 4f, -4f, ms, loop ? 1 : 0, 0f, false, false, false);
    }
}
