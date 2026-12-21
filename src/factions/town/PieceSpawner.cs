using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>Crea los objetos de un edificio.</summary>
    internal static class PieceSpawner
    {
        public static float LongTurn(Model model)
        {
            Size(model, out var low, out var high);
            return high.Y - low.Y > high.X - low.X ? 90f : 0f;
        }

        public static List<Prop> Raise(PlacedLot lot, TownFrame frame, List<Prop> lookouts)
        {
            var props = new List<Prop>();
            var pieces = lot.Lot.Plan.Pieces;
            var made = new Prop[pieces.Length];
            var carries = new bool[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
                if ((pieces[i].Fit & (Fit.Atop | Fit.Hang)) != 0) carries[Base(pieces, i)] = true;
            for (int i = 0; i < pieces.Length; i++)
            {
                var piece = pieces[i];
                var at = frame.World(lot.Local(piece.X, piece.Y));
                at.Z = frame.World(Vector2.Zero).Z;
                if (!Spawn.Ground(at, out var ground)) continue;
                float heading = frame.Heading(lot.Heading + piece.Heading);
                if ((piece.Fit & Fit.Long) != 0) heading += LongTurn(new Model(piece.Model));
                var under = (piece.Fit & (Fit.Atop | Fit.Hang)) != 0 ? made[Base(pieces, i)] : null;
                Prop prop;
                if ((piece.Fit & Fit.Atop) != 0) prop = under == null ? null : Above(piece.Model, under, ground, heading, 0f, true);
                else if ((piece.Fit & Fit.Hang) != 0) prop = under == null ? null : Above(piece.Model, under, ground, heading, piece.Z, false);
                else if ((piece.Fit & (Fit.Flip | Fit.Side)) != 0) prop = Turned(piece.Model, ground, heading, (piece.Fit & Fit.Flip) != 0);
                // Lo que sostiene algo o es grande no puede recolocarse después.
                else if ((piece.Fit & Fit.Long) != 0 || carries[i]) prop = Spawn.Standing(piece.Model, ground, heading);
                else prop = Spawn.Prop(piece.Model, ground, heading);
                made[i] = prop;
                if (prop == null) continue;
                props.Add(prop);
                if ((piece.Fit & Fit.Lookout) != 0) lookouts.Add(prop);
            }
            return props;
        }

        private static int Base(Piece[] pieces, int i) =>
            pieces[i].On >= 0 ? pieces[i].On : (pieces[i].Fit & Fit.Hang) != 0 ? 0 : Math.Max(0, i - 1);

        private static Prop Above(string name, Prop under, Vector3 at, float heading, float drop, bool onTop)
        {
            var model = new Model(name);
            if (!model.IsValid || !model.Request(500)) return null;
            Size(under.Model, out _, out var top);
            Size(model, out var low, out _);
            float height = under.Position.Z + top.Z + (onTop ? 0.02f - low.Z : -drop);
            return Fixed(model, new Vector3(at.X, at.Y, height), heading);
        }

        // Volcada o de lado: restos de coches que hacen de barricada.
        private static Prop Turned(string name, Vector3 ground, float heading, bool flip)
        {
            // Un coche de barricada ya no es una carcasa volcada: es un coche real de escenario.
            if (Scenario.ScenicCars.IsShell(name)) { Scenario.ScenicCars.Offer(ground, heading, name); return null; }
            var model = new Model(name);
            if (!model.IsValid || !model.Request(500)) return null;
            if (ground.DistanceTo2D(Game.Player.Character.Position) < 4f) return null;
            Size(model, out var low, out var high);
            float lift = flip ? high.Z : Math.Max(high.X, -low.X);
            var prop = Fixed(model, new Vector3(ground.X, ground.Y, ground.Z + lift - 0.05f), heading);
            if (prop != null) Function.Call(Hash.SET_ENTITY_ROTATION, prop, 0f, flip ? 180f : 90f, heading, 2, true);
            return prop;
        }

        private static Prop Fixed(Model model, Vector3 at, float heading)
        {
            var prop = World.CreatePropNoOffset(model, at, false);
            if (prop == null) return null;
            prop.Heading = heading;
            prop.IsPositionFrozen = true;
            Function.Call(Hash.SET_ENTITY_LOD_DIST, prop, 450);
            return prop;
        }

        private static void Size(Model model, out Vector3 low, out Vector3 high)
        {
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, model.Hash, min, max);
            low = min.GetResult<Vector3>();
            high = max.GetResult<Vector3>();
        }
    }
}
