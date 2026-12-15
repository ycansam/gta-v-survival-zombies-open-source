using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Rivals.Settlement
{
    internal enum Verdict { Ok, Defer, Reserved, Overlap, Ground, Water, Wall, Vehicle }

    /// <summary>Un edificio con su sitio ya elegido.</summary>
    internal sealed class PlacedLot
    {
        public Lot Lot;
        public Vector2 At;
        public float Heading;
        public List<Footprint> Shapes;

        public Vector2 Local(float x, float y) => TownFrame.Offset(At, Heading, x, y);
    }

    /// <summary>Busca hueco para cada edificio: sin pisar calles ni vecinos y sobre suelo llano.</summary>
    internal sealed class LotSurvey
    {
        private const float Margin = 0.5f, Reach = 44f, Grid = 4f;
        private const int PerStep = 24;
        private static readonly (float X, float Y, float H)[] Shifts =
        {
            (0, 0, 0), (2, 0, 0), (-2, 0, 0), (0, 2, 0), (0, -2, 0), (0, 0, 10), (0, 0, -10),
            (4, 0, 0), (-4, 0, 0), (0, 4, 0), (0, -4, 0),
            (6, 0, 0), (-6, 0, 0), (0, 6, 0), (0, -6, 0), (3, 3, 0), (-3, 3, 0), (3, -3, 0), (-3, -3, 0),
            (8, 0, 0), (-8, 0, 0), (0, 8, 0), (0, -8, 0), (0, 0, 20), (0, 0, -20),
        };

        private readonly TownFrame _frame;
        private readonly List<Footprint> _taken = new List<Footprint>();

        public LotSurvey(TownFrame frame) => _frame = frame;

        /// <summary>
        /// Para lo que no puede faltar: prueba huecos por toda la fortaleza, del más cercano a su sitio al más
        /// lejano, unos pocos por vuelta. Defer mientras queden por probar.
        /// </summary>
        public Verdict Elsewhere(Lot lot, ref int cursor, out PlacedLot placed)
        {
            var spots = new List<Vector2>();
            for (float x = -Reach; x <= Reach; x += Grid)
                for (float y = -Reach; y <= Reach; y += Grid)
                    spots.Add(new Vector2(x, y));
            var home = new Vector2(lot.X, lot.Y);
            spots = spots.OrderBy(s => (s - home).LengthSquared()).ToList();
            for (int n = 0; n < PerStep && cursor < spots.Count * 4; n++, cursor++)
            {
                placed = new PlacedLot { Lot = lot, At = spots[cursor / 4], Heading = lot.Heading + cursor % 4 * 90f };
                placed.Shapes = Measure(placed);
                if (Check(placed) == Verdict.Ok) return Verdict.Ok;
            }
            placed = null;
            return cursor < spots.Count * 4 ? Verdict.Defer : Verdict.Ground;
        }

        /// <summary>Un edificio en el sitio que ya tenía.</summary>
        public PlacedLot Again(Lot lot, Vector2 at, float heading)
        {
            var placed = new PlacedLot { Lot = lot, At = at, Heading = heading };
            placed.Shapes = Measure(placed);
            return placed;
        }

        /// <summary>El jugador está encima: hay que esperar a que se aparte.</summary>
        public bool Occupied(PlacedLot placed)
        {
            var reach = placed.Shapes.SelectMany(s => s.Corners()).Select(c => (c - placed.At).Length())
                .DefaultIfEmpty(0f).Max();
            return Game.Player.Character.Position.DistanceTo2D(_frame.World(placed.At)) < reach + 4f;
        }

        public void Take(PlacedLot lot) => _taken.AddRange(lot.Shapes);

        /// <summary>Huecos ya ocupados por otros, como los contenedores de los tiradores.</summary>
        public void Block(IEnumerable<Footprint> shapes) => _taken.AddRange(shapes);

        /// <param name="note">Qué falló en su sitio y dónde acabó, para ajustar el plano.</param>
        public Verdict Fit(Lot lot, out PlacedLot placed, out string note)
        {
            Verdict verdict = Verdict.Reserved, first = Verdict.Reserved;
            bool original = true;
            foreach (var (x, y, turn) in Shifts)
            {
                placed = new PlacedLot { Lot = lot, At = new Vector2(lot.X + x, lot.Y + y), Heading = lot.Heading + turn };
                placed.Shapes = Measure(placed);
                verdict = Check(placed);
                if (original) first = verdict;
                original = false;
                if (verdict != Verdict.Ok && verdict != Verdict.Defer) continue;
                note = $"{first}>{verdict}@{x},{y},{turn}";
                return verdict;
            }
            placed = null;
            note = $"{first}>{verdict}";
            return verdict;
        }

        private static List<Footprint> Measure(PlacedLot placed)
        {
            var shapes = new List<Footprint>();
            foreach (var piece in placed.Lot.Plan.Pieces.Where(p => (p.Fit & (Settlement.Fit.Atop | Settlement.Fit.Hang)) == 0))
            {
                var model = new Model(piece.Model);
                if (!model.IsValid) continue;
                float degrees = placed.Heading + piece.Heading
                    + ((piece.Fit & Settlement.Fit.Long) != 0 ? PieceSpawner.LongTurn(model) : 0f);
                shapes.Add(Footprint.Measure(model, placed.Local(piece.X, piece.Y), degrees));
            }
            foreach (var bed in placed.Lot.Plan.Beds)
                shapes.Add(Footprint.Box(placed.Local(bed.X, bed.Y), 0.5f, 1.05f, placed.Heading + bed.Heading));
            return shapes;
        }

        private Verdict Check(PlacedLot placed)
        {
            // La muralla interior llega más lejos y no estorba a las calles.
            bool wall = placed.Lot.Quarter == Quarter.Muralla;
            float bound = wall ? TownPlan.WallBound : TownPlan.Bound;
            foreach (var shape in placed.Shapes)
                if (shape.Corners().Any(c => c.Length() > bound) || !wall && TownPlan.Reserved(shape, _frame.Market))
                    return Verdict.Reserved;
            if (placed.Shapes.Any(s => _taken.Any(t => s.Overlaps(t, Margin)))) return Verdict.Overlap;

            var center = _frame.World(Vector2.Zero);
            if (!Spawn.Ground(_frame.World(placed.At), out var anchor)) return Verdict.Defer;
            if (Math.Abs(anchor.Z - center.Z) > 3f) return Verdict.Ground;
            float reach = 0f;
            foreach (var shape in placed.Shapes)
            {
                if (!Spawn.Ground(At(shape.Center, anchor.Z), out var middle)) return Verdict.Defer;
                if (Math.Abs(middle.Z - anchor.Z) > (shape.Large ? 0.8f : 1.5f)) return Verdict.Ground;
                var water = new OutputArgument();
                if (Function.Call<bool>(Hash.GET_WATER_HEIGHT, middle.X, middle.Y, middle.Z + 2f, water)
                    && water.GetResult<float>() > middle.Z) return Verdict.Water;
                reach = Math.Max(reach, shape.Corners().Max(c => (c - placed.At).Length()));
                if (!shape.Large) continue;
                var corners = shape.Corners().Select(c => Spawn.Ground(At(c, anchor.Z), out var g) ? g : middle).ToList();
                if (corners.Max(c => c.Z) - corners.Min(c => c.Z) > 0.8f) return Verdict.Ground;
                var up = new Vector3(0f, 0f, 1.1f);
                for (int i = 0; i < 2; i++)
                    if (GTA.World.Raycast(corners[i] + up, corners[i + 2] + up, IntersectFlags.Map).DidHit) return Verdict.Wall;
            }
            if (GTA.World.GetNearbyVehicles(anchor, Math.Max(2f, reach)).Length > 0) return Verdict.Vehicle;
            // No se levanta nada encima del jugador: se deja para más tarde.
            return Game.Player.Character.Position.DistanceTo2D(anchor) < reach + 4f ? Verdict.Defer : Verdict.Ok;
        }

        private Vector3 At(Vector2 local, float height)
        {
            var at = _frame.World(local);
            return new Vector3(at.X, at.Y, height);
        }
    }
}
