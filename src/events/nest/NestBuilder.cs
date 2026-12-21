using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events
{
    /// <summary>Crea las piezas del nido de una en una por fotograma (nunca de golpe) y respeta el tope de objetos.</summary>
    internal sealed class NestBuilder
    {
        internal sealed class Piece
        {
            public Prop Prop;
            public Vector3 At;
            public int Egg = -1, Health;
        }

        private readonly Vector3 _center;
        private readonly NestPlan _plan;
        private readonly int _brokenAtStart;
        private int _next;

        public NestBuilder(Vector3 center, NestPlan plan, int brokenMask)
        {
            _center = center;
            _plan = plan;
            _brokenAtStart = brokenMask;
        }

        public List<Piece> Pieces { get; } = new List<Piece>();
        public bool Done => _next >= _plan.Specs.Count;

        public void Step()
        {
            if (Done || !PropBudget.HasRoom) return;
            var spec = _plan.Specs[_next++];
            if (spec.Egg >= 0 && (_brokenAtStart >> spec.Egg & 1) == 1) return;
            if (!NestLayout.Exists(spec.Model)) return;
            var at = _center + spec.Offset;
            var prop = Spawn.Prop(spec.Model, at, spec.Heading);
            if (prop == null) return;
            Pieces.Add(new Piece { Prop = prop, At = at, Egg = spec.Egg, Health = Config.NestSettings.EggHealth });
        }

        public void Remove()
        {
            foreach (var piece in Pieces.Where(p => p.Prop != null && p.Prop.Exists())) piece.Prop.Delete();
            Pieces.Clear();
            _next = _plan.Specs.Count;
        }
    }
}
