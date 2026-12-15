using System;
using UltimoRefugio.Camps;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>
    /// Long: su lado largo sigue la fachada. Atop: va encima de otra pieza. Hang: cuelga de ella.
    /// Flip: volcada. Side: de lado. Lookout: arriba se pone un vigía.
    /// </summary>
    [Flags]
    internal enum Fit { None = 0, Long = 1, Atop = 2, Hang = 4, Flip = 8, Side = 16, Lookout = 32 }

    /// <summary>Luces que dibuja el mod: foco que barre, foco fijo, fuego y bombilla.</summary>
    internal enum Glow { Beam, Flood, Fire, Bulb }

    /// <summary>Un objeto de un edificio, en el marco del edificio (+Y es la fachada).</summary>
    internal sealed class Piece
    {
        public Piece(string model, float x, float y, float heading = 0f, Fit fit = Fit.None, float z = 0f, int on = -1)
        {
            Model = model;
            X = x;
            Y = y;
            Heading = heading;
            Fit = fit;
            Z = z;
            On = on;
        }

        public string Model { get; }
        public float X { get; }
        public float Y { get; }
        public float Heading { get; }
        public Fit Fit { get; }
        /// <summary>Cuánto cuelga por debajo de lo que la sostiene.</summary>
        public float Z { get; }
        /// <summary>Pieza que la sostiene; -1 es la anterior (o la primera si cuelga).</summary>
        public int On { get; }
    }

    internal enum Role { Vendor, Worker, Leader, Escort }

    /// <summary>Alguien que trabaja en un edificio.</summary>
    internal sealed class Post
    {
        public Role Role;
        public float X, Y, Heading;
        public string Model, Activity;
        public Stall? Stall;
        public float FrontX, FrontY;
        public float? BedX, BedY;

        public static Post Vendor(float x, float y, string model, string activity, Stall stall, float frontX, float frontY) =>
            new Post { Role = Role.Vendor, X = x, Y = y, Model = model, Activity = activity, Stall = stall, FrontX = frontX, FrontY = frontY };

        public Post Sleeping(float x, float y)
        {
            BedX = x;
            BedY = y;
            return this;
        }
    }

    internal sealed class Blueprint
    {
        public string Name;
        public Piece[] Pieces;
        public Post[] Posts = new Post[0];
        public (float X, float Y, float Heading)[] Beds = new (float, float, float)[0];
        /// <summary>Su primera pieza es la hoguera del barrio.</summary>
        public bool Hearth;
        /// <summary>Luces del edificio; Z es la altura sobre el suelo.</summary>
        public (float X, float Y, float Z, Glow Kind)[] Glows = new (float, float, float, Glow)[0];

        public static Piece P(string model, float x, float y, float heading = 0f, Fit fit = Fit.None,
            float z = 0f, int on = -1) => new Piece(model, x, y, heading, fit, z, on);
    }
}
