using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>
    /// Traduce una intención (<see cref="Act"/>) a tareas y animaciones del juego. Un diccionario que no exista
    /// no hace nada: el personaje se queda quieto. Los clips están sin verificar en juego salvo el de sentarse.
    /// </summary>
    internal static class ActorMoves
    {
        private static readonly Dictionary<Act, (string Dict, string Clip, bool Loop)> Clips = new Dictionary<Act, (string, string, bool)>
        {
            { Act.WatchTv, ("amb@world_human_picnic@male@base", "base", true) },
            { Act.Sit, ("amb@world_human_picnic@male@base", "base", true) },
            { Act.Fight, ("melee@unarmed@streamed_core", "light_punch_a", true) },
            { Act.Hug, ("mp_ped_interaction", "hugs_guy_a", false) },
            { Act.Cry, ("amb@medic@standing@kneel@base", "base", true) },
            { Act.Dead, ("dead", "dead_a", true) },
            { Act.Talk, ("gestures@m@standing@casual", "gesture_hello", false) },
        };

        private static readonly Dictionary<Act, string> Scenarios = new Dictionary<Act, string>
        {
            { Act.Chores, "WORLD_HUMAN_MAID_CLEAN" },
            { Act.Work, "WORLD_HUMAN_CLIPBOARD" },
            { Act.LieDown, "WORLD_HUMAN_BUM_SLUMPED" },
        };

        /// <summary>Pide los diccionarios por adelantado para que la escena no espere.</summary>
        public static void Preload()
        {
            foreach (var clip in Clips.Values) Function.Call(Hash.REQUEST_ANIM_DICT, clip.Dict);
        }

        public static void Apply(Ped ped, Act act, Vector3? to, bool dog)
        {
            ped.Task.ClearAll();
            if (dog) { Dog(ped, act, to); return; }
            switch (act)
            {
                case Act.Follow: Follow(ped); return;
                case Act.Flee: if (to.HasValue) Move(ped, to.Value, 3f); return;
                case Act.Attack: if (to.HasValue) Move(ped, to.Value, 2f); return;
                case Act.Scared:
                    if (to.HasValue) Move(ped, to.Value, 2f);
                    else Function.Call(Hash.TASK_COWER, ped, -1);
                    return;
                case Act.Aim:
                    if (to.HasValue) Function.Call(Hash.TASK_AIM_GUN_AT_COORD, ped, to.Value.X, to.Value.Y, to.Value.Z + 1f, -1, false, false);
                    return;
                case Act.Hurt: Function.Call(Hash.SET_PED_TO_RAGDOLL, ped, 5000, 6000, 0, false, false, false); return;
                case Act.Idle: if (to.HasValue) Move(ped, to.Value, 1f); return;
            }
            if (Scenarios.TryGetValue(act, out var scenario)) Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped, scenario, 0, true);
            else if (Clips.TryGetValue(act, out var clip)) Play(ped, clip.Dict, clip.Clip, clip.Loop);
        }

        private static void Dog(Ped dog, Act act, Vector3? to)
        {
            if (act == Act.Follow) Follow(dog);
            else if (to.HasValue && (act == Act.Flee || act == Act.Idle)) Move(dog, to.Value, 3f);
            else if (act == Act.Bark) Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, dog, "WORLD_DOG_BARKING_ROTTWEILER", 0, true);
            else if (act == Act.LieDown || act == Act.Sit) Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, dog, "WORLD_DOG_SITTING_ROTTWEILER", 0, true);
        }

        public static void Follow(Ped ped) =>
            Function.Call(Hash.TASK_FOLLOW_TO_OFFSET_OF_ENTITY, ped, Game.Player.Character, 0.8f, -1.6f, 0f, 3f, -1, 2f, true);

        public static void Move(Ped ped, Vector3 to, float speed) =>
            Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, ped, to.X, to.Y, to.Z, speed, -1, 0f, 0.5f);

        private static void Play(Ped ped, string dict, string clip, bool loop)
        {
            Function.Call(Hash.REQUEST_ANIM_DICT, dict);
            for (int i = 0; i < 20 && !Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict); i++) Script.Wait(10);
            if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict))
            {
                Diagnostics.StuckLog.Trace($"campaña: no carga la animación {dict}");
                return;
            }
            Function.Call(Hash.TASK_PLAY_ANIM, ped, dict, clip, 4f, -4f, -1, loop ? 1 : 2, 0f, false, false, false);
        }
    }
}
