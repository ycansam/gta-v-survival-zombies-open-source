using System;
using GTA.Math;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>Del plano de la ciudad al mundo.</summary>
    internal sealed class TownFrame
    {
        private readonly Vector3 _center;
        private readonly double _facing;

        public TownFrame(Vector3 center, double facing, Vector3 market)
        {
            _center = center;
            _facing = facing;
            Market = Local(market);
        }

        /// <summary>Dónde quedó el mercado, en el plano.</summary>
        public Vector2 Market { get; }

        public Vector3 World(Vector2 local) => _center + Placement.Rotate(new Vector3(local.X, local.Y, 0f), _facing);

        public float Heading(float localDegrees) => localDegrees + (float)(_facing * 180.0 / Math.PI);

        public Vector2 Local(Vector3 world)
        {
            var at = Placement.Rotate(world - _center, -_facing);
            return new Vector2(at.X, at.Y);
        }

        /// <summary>Punto a (x, y) de un ancla girada.</summary>
        public static Vector2 Offset(Vector2 anchor, float degrees, float x, float y)
        {
            var moved = Placement.Rotate(new Vector3(x, y, 0f), degrees * Math.PI / 180.0);
            return anchor + new Vector2(moved.X, moved.Y);
        }
    }
}
