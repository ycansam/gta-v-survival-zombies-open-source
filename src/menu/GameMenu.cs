using UltimoRefugio.Config;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Menus
{
    internal enum MenuChoice { None, Save, Load, Customize, NewGame, Bag }

    /// <summary>Ayuda con todos los controles y las acciones de partida.</summary>
    internal sealed class GameMenu
    {
        private static readonly string[] Rows =
            { "Seguir jugando", "Guardar partida", "Cargar última partida", "Cambiar personaje", "Nueva partida", "Abrir la mochila" };
        private static readonly string[] Help =
        {
            "MANDO                                         TECLADO",
            "Cruceta derecha: actuar                       E",
            "  (saquear, registrar, reclutar, repostar, quemar nido)",
            "Mantener cruceta derecha: fijar/mejorar       B fijar, N mejorar",
            "  el refugio",
            "Mantener cruceta izquierda: guardar           F5 guardar, F9 cargar",
            "Cruceta arriba: este menú                     H",
            "                                              F10 apagar el mod",
            "                                              I mochila",
            "Mapa: verde comida, blanco medicinas, naranja armas, morado materiales,",
            "rojo nidos y enemigos, azul militares, amarillo campamentos.",
        };

        private readonly Panel _panel = new Panel();
        private bool _confirmingNewGame;

        public bool IsOpen { get; private set; }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            _confirmingNewGame = false;
            _panel.Reset();
        }

        public MenuChoice Update()
        {
            // El móvil no existe en este mundo: la cruceta arriba abre la ayuda.
            Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, (int)Controls.PadMenu, true);
            if (!IsOpen)
            {
                if (Game.LastInputMethod == InputMethod.GamePad
                    && Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)Controls.PadMenu)) Toggle();
                return MenuChoice.None;
            }
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            _panel.Navigate(Rows.Length);
            var rows = (string[])Rows.Clone();
            if (_confirmingNewGame) rows[4] = "¿Seguro? Pulsa otra vez: se borra la partida actual";
            _panel.Draw("Último Refugio - Ayuda", rows, Help);
            if (Panel.Cancelled) Toggle();
            if (!IsOpen || !Panel.Accepted) return MenuChoice.None;

            var choice = (MenuChoice)_panel.Selected;
            if (choice == MenuChoice.NewGame && !_confirmingNewGame)
            {
                _confirmingNewGame = true;
                return MenuChoice.None;
            }
            Toggle();
            return choice;
        }
    }
}
