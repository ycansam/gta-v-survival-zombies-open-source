using System.Collections.Generic;
using System.Linq;
using GTA;

namespace UltimoRefugio.Infected
{
    /// <summary>Consulta de solo lectura: si algún infectado va ahora a por el jugador.</summary>
    internal static class Chasers
    {
        // Quien acaba de perderlo de vista a poca distancia todavía se le echa encima.
        private const int FreshMs = 5000;
        private const float Near = 30f;

        public static bool Any(IEnumerable<InfectedPed> horde, Ped player) => horde.Any(m => !m.IsGone
            && (m.Target == player
                || Game.GameTime - m.ChasedAt < FreshMs && m.Ped.Position.DistanceTo(player.Position) < Near));
    }
}
