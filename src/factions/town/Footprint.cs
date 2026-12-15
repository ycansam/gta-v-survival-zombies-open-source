using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>Lo que ocupa algo en planta: un rectángulo girado.</summary>
    internal struct Footprint
    {
        public Vector2 Center;
        public float HalfX, HalfY, Degrees;

        public static Footprint Box(Vector2 center, float halfX, float halfY, float degrees) =>
            new Footprint { Center = center, HalfX = halfX, HalfY = halfY, Degrees = degrees };

        /// <summary>Con las medidas reales del modelo, que puede no estar centrado en su origen.</summary>
        public static Footprint Measure(Model model, Vector2 at, float degrees)
        {
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, model.Hash, min, max);
            Vector3 low = min.GetResult<Vector3>(), high = max.GetResult<Vector3>();
            var middle = TownFrame.Offset(at, degrees, (low.X + high.X) / 2f, (low.Y + high.Y) / 2f);
            return Box(middle, (high.X - low.X) / 2f, (high.Y - low.Y) / 2f, degrees);
        }

        public bool Large => Math.Max(HalfX, HalfY) >= 1.5f;

        public Vector2[] Corners()
        {
            var self = this;
            return new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) }
                .Select(c => TownFrame.Offset(self.Center, self.Degrees, c.Item1 * self.HalfX, c.Item2 * self.HalfY))
                .ToArray();
        }

        public bool Overlaps(Footprint other, float margin)
        {
            var mine = Corners();
            var theirs = other.Corners();
            // Se separan si en alguno de los cuatro ejes no se tocan sus sombras.
            foreach (float degrees in new[] { Degrees, Degrees + 90f, other.Degrees, other.Degrees + 90f })
            {
                var axis = TownFrame.Offset(Vector2.Zero, degrees, 1f, 0f);
                float Shadow(Vector2 p) => p.X * axis.X + p.Y * axis.Y;
                if (mine.Max(Shadow) + margin <= theirs.Min(Shadow) || theirs.Max(Shadow) + margin <= mine.Min(Shadow))
                    return false;
            }
            return true;
        }

        public bool Touches(Vector2 circle, float radius)
        {
            var local = TownFrame.Offset(Vector2.Zero, -Degrees, circle.X - Center.X, circle.Y - Center.Y);
            float x = local.X - Math.Max(-HalfX, Math.Min(HalfX, local.X));
            float y = local.Y - Math.Max(-HalfY, Math.Min(HalfY, local.Y));
            return x * x + y * y < radius * radius;
        }
    }
}
