using System.Collections.Generic;
using GTA;

namespace UltimoRefugio.Spawning
{
    /// <summary>Repasa a toda la gente del mundo y baja al suelo a quien haya quedado en el aire.</summary>
    internal static class GroundKeeper
    {
        // El centro de una persona de pie está a un metro del suelo.
        private const float Floating = 1.8f;

        private static readonly HashSet<int> Raised = new HashSet<int>();

        /// <summary>Quien está subido a propósito no se baja.</summary>
        public static void Exempt(Ped ped) => Raised.Add(ped.Handle);

        public static void Sweep(Ped player)
        {
            foreach (var ped in World.GetAllPeds())
            {
                if (ped == player || Raised.Contains(ped.Handle) || !ped.Exists() || ped.IsDead || !ped.IsHuman) continue;
                if (ped.IsInVehicle() || ped.IsRagdoll || ped.IsInWater || ped.HeightAboveGround < Floating) continue;
                // Nadie se teletransporta a la vista: solo se corrige a quien está lejos o fuera de pantalla, y nunca a los militares ni guardias.
                if (ped.IsOnScreen || ped.Position.DistanceTo(player.Position) < 60f || UltimoRefugio.Survivors.Defenders.IsDefender(ped)) continue;
                // Sin suelo cargado todavía se corrige en una pasada posterior.
                if (Spawn.Ground(ped.Position, out var ground) && ped.Position.Z - ground.Z > Floating)
                    ped.Position = ground;
            }
        }
    }
}
