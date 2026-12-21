using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Events
{
    /// <summary>Una pieza del nido: modelo, sitio respecto al centro y, si es un huevo, su número.</summary>
    internal sealed class NestSpec
    {
        public string Model;
        public Vector3 Offset;
        public float Heading;
        public int Egg = -1;
    }

    internal sealed class NestPlan
    {
        public string Noun = "huevos";
        public readonly List<NestSpec> Specs = new List<NestSpec>();
        public int EggCount;
    }

    /// <summary>Qué lleva cada nido y dónde: núcleo, elementos secundarios (rompibles) y restos. Reparto fijo por nido.</summary>
    internal static class NestLayout
    {
        private static readonly Dictionary<string, bool> Known = new Dictionary<string, bool>();

        // Nombres comprobados contra menyooStuff/PropList.txt; Exists los vuelve a comprobar en el juego.
        private static readonly string[] CoreChain = { "prop_seabrain_01", "prop_cs_brain_chunk", "prop_alien_egg_01" };
        private static readonly string[][] EggChains =
        {
            new[] { "prop_alien_egg_01" },
            new[] { "xm_prop_body_bag", "prop_alien_egg_01" },
            new[] { "prop_feed_sack_01", "prop_cs_sack_01", "prop_alien_egg_01" },
        };
        private static readonly string[] Nouns = { "huevos", "capullos", "sacos" };
        private static readonly (string Model, float Min, float Max)[] Debris =
        {
            ("prop_cs_brain_chunk", 0.4f, 1.2f), ("prop_cs_brain_chunk", 0.4f, 1.4f), ("prop_cs_brain_chunk", 1f, 2f),
            ("p_clothtarp_s", 2.5f, 4.5f), ("p_clothtarp_up_s", 3f, 5f), ("p_clothtarp_down_s", 3f, 5.5f),
            ("prop_cs_rope_tie_01", 1.5f, 3.5f), ("prop_cs_rope_tie_01", 2f, 4.5f),
            ("xm_prop_body_bag", 3.5f, 5.5f), ("xm_prop_body_bag", 3.5f, 6f),
            ("v_ind_cfcarcass1", 2.8f, 4.5f), ("v_res_d_ramskull", 2f, 4f),
            ("prop_rub_binbag_sd_01", 4f, 6f), ("prop_rub_litter_03", 3f, 6f), ("prop_rub_litter_04", 3f, 6f),
        };

        public static bool Exists(string name)
        {
            if (Known.TryGetValue(name, out bool ok)) return ok;
            var model = new Model(name);
            return Known[name] = model.IsValid && model.IsInCdImage;
        }

        public static NestPlan Plan(int site)
        {
            var random = new Random(site * 7919 + 13);
            var plan = new NestPlan();
            string core = First(CoreChain);
            if (core != null) plan.Specs.Add(new NestSpec { Model = core, Offset = Vector3.Zero, Heading = Angle(random) });
            int kind = (site / 2 + site) % EggChains.Length;
            string egg = First(EggChains[kind]);
            if (egg != null)
            {
                plan.Noun = egg == EggChains[kind][0] ? Nouns[kind] : Nouns[0];
                int count = Config.NestSettings.Tier(site).Eggs;
                double turn = random.NextDouble() * Math.PI * 2;
                for (int i = 0; i < count; i++)
                {
                    double angle = turn + i * Math.PI * 2 / count + (random.NextDouble() - 0.5) * 0.5;
                    float distance = 2.3f + (float)random.NextDouble() * 1.4f;
                    plan.Specs.Add(new NestSpec { Model = egg, Offset = Ring(angle, distance), Heading = Angle(random), Egg = i });
                }
                plan.EggCount = count;
            }
            foreach (var (model, min, max) in Debris)
            {
                double angle = random.NextDouble() * Math.PI * 2;
                float distance = min + (float)random.NextDouble() * (max - min);
                plan.Specs.Add(new NestSpec { Model = model, Offset = Ring(angle, distance), Heading = Angle(random) });
            }
            return plan;
        }

        private static string First(string[] chain)
        {
            foreach (string name in chain) if (Exists(name)) return name;
            return null;
        }

        private static Vector3 Ring(double angle, float distance) =>
            new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * distance;

        private static float Angle(Random random) => (float)random.NextDouble() * 360f;
    }
}
