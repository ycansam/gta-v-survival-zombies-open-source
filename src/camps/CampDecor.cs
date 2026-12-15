using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Camps
{
    /// <summary>Trastos arrimados a la cara interior del muro y un par de focos: ambiente sin estorbar.</summary>
    internal static class CampDecor
    {
        private const float Step = 2.2f, Inward = 2.6f, FreeCenter = 13f;
        private static readonly string[] Junk =
        {
            "prop_rub_tyre_01", "prop_rub_tyre_02", "prop_barrel_02a", "prop_barrel_01a", "prop_rub_couch01",
            "prop_rub_couch02", "prop_rub_cabinet01", "prop_rub_binbag_01", "prop_rub_binbag_03", "prop_rub_binbag_04",
            "prop_cs_cardbox_01", "prop_boxpile_06a", "prop_pallet_02a", "prop_pallet_pile_01", "prop_gascyl_01a",
            "prop_jerrycan_01a", "prop_watercrate_01", "prop_rub_matress_01",
        };

        public static List<Prop> Furnish(Enclosure shape)
        {
            var props = new List<Prop>();
            var random = new Random((int)shape.Center.X * 31 ^ (int)shape.Center.Y);
            var gates = shape.Gates.Select(g => (g.From + g.To) * 0.5f).ToList();
            var towers = shape.TowerSpots().ToList();
            int side = 0;
            foreach (var (from, to) in shape.Sides)
            {
                var along = to - from;
                float length = along.Length();
                along.Normalize();
                var inward = shape.Center - (from + to) * 0.5f;
                inward.Normalize();
                for (float t = 2f; t < length - 2f; t += Step)
                {
                    var at = from + along * t + inward * Inward;
                    int pick = random.Next(Junk.Length);
                    float turn = random.Next(360);
                    if (random.Next(100) >= 55 || at.DistanceTo2D(shape.Center) < FreeCenter
                        || gates.Any(g => g.DistanceTo2D(at) < 8f) || towers.Any(p => p.DistanceTo2D(at) < 5f)) continue;
                    Add(props, Junk[pick], at, turn);
                }
                // Focos de obra en dos lados opuestos, mirando hacia dentro.
                if (side == 1 || side == 5)
                {
                    var middle = (from + to) * 0.5f + inward * 3.5f;
                    float heading = (float)(Math.Atan2(inward.Y, inward.X) * 180.0 / Math.PI) + 90f;
                    Add(props, "prop_worklight_03b", middle, heading);
                    if (side == 1) Add(props, "prop_generator_01a", middle + along * 1.8f, heading);
                }
                side++;
            }
            return props;
        }

        private static void Add(List<Prop> props, string name, Vector3 at, float heading)
        {
            var prop = Spawn.Prop(name, Spawn.Ground(at, out var ground) ? ground : at, heading);
            if (prop != null) props.Add(prop);
        }
    }
}
