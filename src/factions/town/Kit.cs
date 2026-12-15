using System;
using static UltimoRefugio.Rivals.Settlement.Blueprint;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>Las construcciones propias de un bando, y las que comparten.</summary>
    internal sealed class Kit
    {
        public Func<Blueprint> Gate, Lamp, Garland, Booth, Tall, Shack, Shelter, Tent, Debris, Barrel;
        public Func<bool, Blueprint> Stretch, Bastion;
        public string[] Boxes;

        public static Blueprint Make(string name, params Piece[] pieces) => new Blueprint { Name = name, Pieces = pieces };

        /// <summary>Cercado de chapa con una lona por techo.</summary>
        public static Blueprint Chabola()
        {
            var plan = Make("chabola de chapa", P("prop_fnccorgm_02a", 0f, -1.6f), P("prop_fnccorgm_02a", -2.2f, 0f, 90f),
                P("prop_fnccorgm_02a", 2.2f, 0f, 90f), P("prop_skid_tent_cloth", 0f, 0f, 0f, Fit.Atop, 0f, 0),
                P("prop_barrel_02a", 3f, 1.8f), P("prop_rub_cardpile_01", -3f, 1.6f));
            plan.Beds = new[] { (-0.8f, -0.3f, 0f), (0.8f, -0.3f, 0f) };
            return plan;
        }

        /// <summary>Bombillas colgadas de lado a lado de la calle.</summary>
        public static Blueprint Guirnalda(string pole)
        {
            var plan = Make("guirnalda", P(pole, 0f, -5.4f), P(pole, 0f, 5.4f),
                P("prop_barebulb_01", 0f, -3.6f, 0f, Fit.Hang, 0.4f, 0), P("prop_barebulb_01", 0f, -1.8f, 0f, Fit.Hang, 0.7f, 0),
                P("prop_barebulb_01", 0f, 0f, 0f, Fit.Hang, 0.8f, 0), P("prop_barebulb_01", 0f, 1.8f, 0f, Fit.Hang, 0.7f, 0),
                P("prop_barebulb_01", 0f, 3.6f, 0f, Fit.Hang, 0.4f, 0));
            plan.Glows = new[] { (0f, -2.2f, 3.4f, Glow.Bulb), (0f, 2.2f, 3.4f, Glow.Bulb) };
            return plan;
        }

        public static Post Guard(float x, float y, string model) =>
            new Post { Role = Role.Escort, X = x, Y = y, Heading = -90f, Model = model, Activity = "WORLD_HUMAN_GUARD_STAND" };

        public static Post Worker(float x, float y, float heading, string model, string activity) =>
            new Post { Role = Role.Worker, X = x, Y = y, Heading = heading, Model = model, Activity = activity };
    }
}
