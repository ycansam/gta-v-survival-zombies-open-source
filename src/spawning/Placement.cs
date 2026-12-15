using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Spawning
{
    /// <summary>Mira el terreno antes de colocar: llano, al alcance del centro y fuera de paredes.</summary>
    internal static class Placement
    {
        private const float MaxStep = 2f, Chest = 1.1f;

        public static bool Open(Vector3 center, Vector3 wanted, out Vector3 spot)
        {
            if (!Spawn.Ground(wanted, out spot) || Math.Abs(spot.Z - center.Z) > MaxStep) return false;
            var height = new Vector3(0f, 0f, Chest);
            if (GTA.World.Raycast(center + height, spot + height, IntersectFlags.Map | IntersectFlags.Objects).DidHit) return false;
            var water = new OutputArgument();
            return !(Function.Call<bool>(Hash.GET_WATER_HEIGHT, spot.X, spot.Y, spot.Z + 2f, water)
                && water.GetResult<float>() > spot.Z);
        }

        /// <summary>El punto pedido o, si está ocupado, otro a su lado igual de lejos del centro.</summary>
        public static bool Near(Vector3 center, Vector3 wanted, out Vector3 spot)
        {
            var offset = wanted - center;
            for (int i = 0; i < 8; i++)
            {
                // 0, +25, -25, +50, -50... grados, y cada vez algo más hacia dentro.
                double turn = (i + 1) / 2 * (i % 2 == 0 ? -0.44 : 0.44);
                float keep = 1f - i * 0.07f;
                var moved = center + Rotate(offset, turn) * keep;
                if (Open(center, new Vector3(moved.X, moved.Y, wanted.Z), out spot)) return true;
            }
            spot = Vector3.Zero;
            return false;
        }

        public static Vector3 Rotate(Vector3 v, double radians) => new Vector3(
            (float)(v.X * Math.Cos(radians) - v.Y * Math.Sin(radians)),
            (float)(v.X * Math.Sin(radians) + v.Y * Math.Cos(radians)), v.Z);
    }
}
