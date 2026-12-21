using GTA;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Companion
{
    /// <summary>
    /// Único sitio donde se decide el estado del perro. Prioridad, de mayor a menor:
    /// Riding (viaja en el coche) / Waiting (jugador en vehículo, perro oculto) > FleeWith (sprint sin combate) > Close (sigilo) > Attack (hay objetivo,
    /// aunque estés herido: te defiende) > Close (herido sin amenaza) > Follow.
    /// </summary>
    internal sealed class DogBrain
    {
        private const int HoldMs = 600;
        private int _changedAt;

        public DogState State { get; private set; } = DogState.Follow;

        // Prioridades altas: cambian al instante, y no se quedan retenidas.
        private static bool High(DogState s) => s == DogState.Riding || s == DogState.Waiting || s == DogState.FleeWith;

        public DogState Decide(DogContext c)
        {
            var next = c.InVehicle ? (c.DogRides ? DogState.Riding : DogState.Waiting)
                : c.Fleeing ? DogState.FleeWith
                : c.Stealth ? DogState.Close
                : c.HasTarget ? DogState.Attack
                : c.Hurt ? DogState.Close
                : DogState.Follow;
            // Histéresis: el estado actual se mantiene 600 ms salvo prioridades altas.
            if (next != State && !High(next) && !High(State) && Game.GameTime - _changedAt < HoldMs) return State;
            if (next != State)
            {
                _changedAt = Game.GameTime;
                Breadcrumb.Step("perro: estado " + next);
                State = next;
            }
            return State;
        }
    }
}
