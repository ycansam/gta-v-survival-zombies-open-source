using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Camps
{
    /// <summary>Un sitio para dormir: dónde está y a qué altura queda su superficie.</summary>
    internal struct Bed
    {
        public Vector3 At;
        public float Heading, Top;
    }

    /// <summary>Camas y la postura de dormir sobre ellas.</summary>
    internal static class Bedding
    {
        public static readonly string[] Simple = { "prop_skid_sleepbag_1", "prop_rub_matress_01" };
        public static readonly string[] Cot = { "gr_prop_gr_campbed_01", "v_med_emptybed", "prop_rub_matress_01" };

        // El cuerpo se coloca por su centro, algo por encima de la cama.
        private const float RootHeight = 1f;
        private static readonly (string Dict, string Clip)[] Poses =
        {
            ("timetable@tracy@sleep@", "idle_c"),
            ("savecouch@", "t_sleep_loop_couch"),
        };

        /// <summary>Pone la cama en el suelo; si no se puede, queda el sitio para dormir en el suelo.</summary>
        public static Bed Make(string[] models, Vector3 at, float heading, out Prop prop)
        {
            prop = null;
            foreach (var name in models.Where(n => new Model(n).IsValid))
            {
                prop = Spawn.Standing(name, at, heading);
                if (prop != null) break;
            }
            float top = at.Z;
            if (prop != null)
            {
                var min = new OutputArgument();
                var max = new OutputArgument();
                Function.Call(Hash.GET_MODEL_DIMENSIONS, prop.Model.Hash, min, max);
                top = prop.Position.Z + max.GetResult<Vector3>().Z;
            }
            return new Bed { At = at, Heading = heading, Top = top };
        }

        public static bool Lying(Ped ped) => Poses.Any(p =>
                Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, ped, p.Dict, p.Clip, 3))
            || Function.Call<bool>(Hash.IS_PED_ACTIVE_IN_SCENARIO, ped)
                && Function.Call<bool>(Hash.IS_PED_USING_SCENARIO, ped, "WORLD_HUMAN_SUNBATHE_BACK");

        public static void Lay(Ped ped, Bed bed)
        {
            float z = bed.Top + RootHeight;
            foreach (var (dict, clip) in Poses)
            {
                if (!Function.Call<bool>(Hash.DOES_ANIM_DICT_EXIST, dict)) continue;
                Function.Call(Hash.REQUEST_ANIM_DICT, dict);
                // Aún cargando: se acuesta en la siguiente vuelta.
                if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict)) return;
                Function.Call(Hash.TASK_PLAY_ANIM_ADVANCED, ped, dict, clip, bed.At.X, bed.At.Y, z,
                    0f, 0f, bed.Heading, 8f, 8f, -1, 1, 0f, 2, 0);
                return;
            }
            Function.Call(Hash.TASK_START_SCENARIO_AT_POSITION, ped, "WORLD_HUMAN_SUNBATHE_BACK",
                bed.At.X, bed.At.Y, z, bed.Heading, 0, false, true);
        }
    }
}
