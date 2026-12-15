using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Infected
{
    /// <summary>Cómo rodean los infectados un vehículo ocupado.</summary>
    internal static class VehicleAssault
    {
        /// <summary>Cada atacante va a su propio hueco, repartidos por todo el contorno.</summary>
        public static void Surround(Ped attacker, Vehicle vehicle, float speed)
        {
            var half = Half(vehicle);
            double angle = (attacker.Handle * 137 % 360) * Math.PI / 180.0;
            float x = (float)Math.Cos(angle) * (half.X + 0.5f);
            float y = (float)Math.Sin(angle) * (half.Y + 0.5f);
            Function.Call(Hash.TASK_FOLLOW_TO_OFFSET_OF_ENTITY, attacker, vehicle, x, y, 0f, speed, -1, 0.3f, true);
        }

        /// <summary>Pegado a la chapa por cualquier lado.</summary>
        public static bool InReach(Ped attacker, Vehicle vehicle)
        {
            var half = Half(vehicle);
            var local = vehicle.GetPositionOffset(attacker.Position);
            return Math.Abs(local.X) < half.X + 1.2f && Math.Abs(local.Y) < half.Y + 1.2f && Math.Abs(local.Z) < 2.5f;
        }

        private static Vector3 Half(Vehicle vehicle)
        {
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, vehicle.Model.Hash, min, max);
            return (max.GetResult<Vector3>() - min.GetResult<Vector3>()) * 0.5f;
        }
    }
}
