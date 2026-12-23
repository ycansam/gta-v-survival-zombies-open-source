using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Enterables
{
    /// <summary>Comprueba tras un teletransporte que se ha quedado de verdad dentro, y aterriza sin caer al vacío.</summary>
    internal static class InteriorCheck
    {
        private const float MaxHeightError = 3.5f, CeilingReach = 30f;
        private const int SettleMs = 800;

        /// <summary>Dentro de un interior, a la altura pedida y con techo encima (en un tejado no lo hay).</summary>
        public static bool Inside(Ped player, float expectedZ)
        {
            int give = Game.GameTime + SettleMs;
            while (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, player) == 0)
            {
                if (Game.GameTime >= give) return Fail(player, expectedZ, "sin interior");
                Script.Wait(50);
            }
            var at = player.Position;
            if (Math.Abs(at.Z - expectedZ) > MaxHeightError) return Fail(player, expectedZ, "altura");
            bool ceiling = World.Raycast(at + new Vector3(0f, 0f, 0.8f), at + new Vector3(0f, 0f, CeilingReach),
                IntersectFlags.Map | IntersectFlags.Objects, player).DidHit;
            return ceiling || Fail(player, expectedZ, "sin techo");
        }

        /// <summary>Mueve al jugador y lo sujeta hasta que carga la colisión del destino.</summary>
        public static void Land(Ped player, Vector3 to, int timeoutMs)
        {
            player.IsPositionFrozen = true;
            player.Position = to;
            int give = Game.GameTime + timeoutMs;
            do
            {
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
                Script.Wait(100);
            }
            while (Game.GameTime < give && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, player));
            player.Position = to;
            player.IsPositionFrozen = false;
        }

        private static bool Fail(Ped player, float expectedZ, string why)
        {
            var p = player.Position;
            Diagnostics.StuckLog.Trace($"[sitios] destino rechazado ({why}) en ({p.X:0},{p.Y:0},{p.Z:0}) z pedida={expectedZ:0}");
            return false;
        }
    }
}
