using GTA;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>Aspecto y gestos de un infectado: andar arrastrado, cara y zarpazos.</summary>
    internal sealed class ZombieLook
    {
        private const string Claws = "anim@ingame@melee@unarmed@streamed_variations_zombie";
        private const string Swipes = "anim@ingame@melee@unarmed@streamed_core_zombie";
        private static readonly (string Dict, string Name)[] Attacks =
        {
            (Claws, "heavy_punch_a_var_1"), (Claws, "heavy_punch_b_var_1"), (Claws, "heavy_punch_b_var_2"),
            (Claws, "heavy_punch_c_var_1"), (Swipes, "short_0_punch"), (Swipes, "walking_punch"),
        };

        private readonly string _walk;
        private bool _walkApplied;

        public ZombieLook(string walk = null) => _walk = walk ?? InfectedSettings.Walk;

        public static (string Dict, string Name) RandomAttack() => Attacks[Spawn.Next(0, Attacks.Length)];

        // Los recursos se cargan en diferido: se reintenta en cada llamada lenta.
        public void Apply(Ped ped)
        {
            // Los ataques se precargan para que el primer golpe no salga en blanco.
            Function.Call(Hash.REQUEST_ANIM_DICT, Claws);
            Function.Call(Hash.REQUEST_ANIM_DICT, Swipes);
            if (_walkApplied) return;
            Function.Call(Hash.REQUEST_ANIM_SET, _walk);
            if (!Function.Call<bool>(Hash.HAS_ANIM_SET_LOADED, _walk)) return;
            Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, ped, _walk, 1f);
            Function.Call(Hash.SET_FACIAL_IDLE_ANIM_OVERRIDE, ped, "mood_normal_1", InfectedSettings.FaceDict);
            _walkApplied = true;
        }

        /// <summary>Recupera el andar arrastrado tras haberlo soltado para correr.</summary>
        public void Drag(Ped ped)
        {
            _walkApplied = false;
            Apply(ped);
        }

        public static void Play(Ped ped, string dict, string name, int duration, int flags)
        {
            Function.Call(Hash.REQUEST_ANIM_DICT, dict);
            if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict))
                Function.Call(Hash.TASK_PLAY_ANIM, ped, dict, name, 4f, -4f, duration, flags, 0f, false, false, false);
        }
    }
}
