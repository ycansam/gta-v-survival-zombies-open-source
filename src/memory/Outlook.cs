using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Memory
{
    /// <summary>Hacia dónde mirar al cargar el mundo: al ir rápido, por delante del jugador.</summary>
    internal static class Outlook
    {
        private const float FastSpeed = 12f, Seconds = 7f, MaxLead = 300f;

        public static bool Fast(Ped player) => player.CurrentVehicle is Vehicle v && v.Speed > FastSpeed;

        public static Vector3 Focus(Ped player)
        {
            if (!Fast(player)) return player.Position;
            var vehicle = player.CurrentVehicle;
            var direction = vehicle.Velocity;
            direction.Z = 0f;
            direction.Normalize();
            var focus = player.Position + direction * Math.Min(MaxLead, vehicle.Speed * Seconds);
            // Se pide el suelo de delante para poder colocar cosas en él.
            Function.Call(Hash.REQUEST_ADDITIONAL_COLLISION_AT_COORD, focus.X, focus.Y, focus.Z);
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD, focus.X, focus.Y, focus.Z);
            return focus;
        }
    }
}
