using System;
using System.Linq;
using UltimoRefugio.Actions;

namespace ActionSim
{
    internal static class StateChecks
    {
        public static void Run(Action<bool, string> check)
        {
            var states = Enum.GetValues(typeof(GameState)).Cast<GameState>().ToList();
            var actions = Enum.GetValues(typeof(ActionId)).Cast<ActionId>().ToList();
            foreach (var state in states)
            {
                check(StateTable.Allows(state, ActionId.Toggle), $"apagar el mod debe valer en {state}");
                check(state == GameState.Free || StateTable.Priority(state) > 0, $"{state} sin prioridad");
                check(!(StateTable.IsModal(state) && StateTable.IsLongAction(state)), $"{state} modal y tarea a la vez");
                check(StateTable.CancelsWork(state) == StateTable.IsModal(state), $"{state}: cancelar tareas");
            }
            check(actions.All(a => StateTable.Allows(GameState.Free, a)), "libre permite todo");
            foreach (var state in states.Where(StateTable.IsModal))
            {
                var own = state == GameState.Menu ? ActionId.Menu : state == GameState.Inventory ? ActionId.Backpack
                    : state == GameState.Journal ? ActionId.Journal : ActionId.Toggle;
                foreach (var action in actions)
                    check(StateTable.Allows(state, action) == (action == ActionId.Toggle || action == own), $"{state} no debe permitir {action}");
            }
            foreach (var state in states.Where(StateTable.IsLongAction))
            {
                check(StateTable.Allows(state, ActionId.Interact), $"{state}: actuar cancela");
                check(StateTable.Allows(state, ActionId.Backpack), $"{state}: la mochila se puede abrir (y cancela)");
                foreach (var banned in new[] { ActionId.PlaceRefuge, ActionId.UpgradeRefuge, ActionId.ClaimCar, ActionId.DogCall, ActionId.Repair, ActionId.Engine })
                    check(!StateTable.Allows(state, banned), $"{state} no debe permitir {banned}");
            }

            check(StateResolver.Resolve(default(StateFlags)) == GameState.Free, "sin nada: libre");
            check(StateResolver.Resolve(new StateFlags { Inventory = true, Dropdown = true }) == GameState.Dropdown, "el desplegable manda sobre la mochila");
            check(StateResolver.Resolve(new StateFlags { Menu = true, Repairing = true }) == GameState.Menu, "un panel manda sobre la tarea");
            check(StateResolver.Resolve(new StateFlags { Dead = true, Menu = true, Loading = true }) == GameState.Dead, "la muerte manda sobre todo");
            foreach (var field in typeof(StateFlags).GetFields())
            {
                object flags = default(StateFlags);
                field.SetValue(flags, true);
                check(StateResolver.Resolve((StateFlags)flags).ToString() == field.Name, $"la marca {field.Name} no da su estado");
            }
        }
    }
}
