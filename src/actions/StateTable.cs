using System.Collections.Generic;

namespace UltimoRefugio.Actions
{
    /// <summary>Prioridades de los estados y tabla de qué acción vale en cada uno.</summary>
    internal static class StateTable
    {
        // Con una tarea en marcha: se puede cancelar (actuar), abrir un panel (la cancela) y lo que no mueve ni cambia nada.
        private static readonly HashSet<ActionId> Working = new HashSet<ActionId>
        {
            ActionId.Interact, ActionId.Menu, ActionId.Backpack, ActionId.Journal, ActionId.Toggle, ActionId.Load, ActionId.Save,
            ActionId.Music, ActionId.NightFilter, ActionId.Flashlight, ActionId.Debug, ActionId.DogLook,
        };

        public static int Priority(GameState state)
        {
            switch (state)
            {
                case GameState.Dead: return 100;
                case GameState.Loading: return 95;
                case GameState.Creating: return 92;
                case GameState.Cinematic: return 90;
                case GameState.Sleeping: return 85;
                case GameState.Dropdown: return 80;
                case GameState.Menu: return 70;
                case GameState.Upgrading:
                case GameState.Hiring:
                case GameState.Talking:
                case GameState.Trading: return 65;
                case GameState.Looting: return 62;
                case GameState.Inventory: return 60;
                case GameState.Journal: return 55;
                case GameState.Searching:
                case GameState.Repairing:
                case GameState.Armoring:
                case GameState.Resting:
                case GameState.Unjamming: return 40;
                default: return 0;
            }
        }

        /// <summary>Tarea con duración: no es un panel, pero excluye a otras tareas.</summary>
        public static bool IsLongAction(GameState state) =>
            state == GameState.Searching || state == GameState.Repairing || state == GameState.Armoring
            || state == GameState.Resting || state == GameState.Unjamming;

        /// <summary>La entrada es de la interfaz: el juego y el mundo no reciben nada.</summary>
        public static bool IsModal(GameState state) => state != GameState.Free && !IsLongAction(state);

        /// <summary>Al entrar en este estado se cancela la tarea en marcha.</summary>
        public static bool CancelsWork(GameState state) => IsModal(state);

        public static bool Allows(GameState state, ActionId action)
        {
            if (action == ActionId.Toggle) return true;
            switch (state)
            {
                case GameState.Free: return true;
                case GameState.Menu: return action == ActionId.Menu;
                case GameState.Inventory: return action == ActionId.Backpack;
                case GameState.Journal: return action == ActionId.Journal;
                default: return IsLongAction(state) && Working.Contains(action);
            }
        }
    }
}
