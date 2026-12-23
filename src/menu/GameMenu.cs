using UltimoRefugio.Config;
using UltimoRefugio.Ui;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Menus
{
    internal enum MenuChoice { None, Save, Load, NewGame, Bag, PersonalCar, DogToRefuge, LeaveInterior, SkipObjective, Help, Controls, Back, Journal, Music, ReleaseCar, FirstPerson }

    /// <summary>Menú de partida (cruceta arriba o H): acciones, confirmaciones y ayuda de controles.</summary>
    internal sealed class GameMenu
    {
        private enum Screen { Main, More, Confirm, Controls, FirstPerson }

        private readonly Panel _nav = new Panel();
        private readonly HoldConfirm _hold = new HoldConfirm();
        private Screen _screen;
        // Página de la que se vino a confirmar o a ver los controles.
        private Screen _page;
        private MenuRow _pending;

        public bool IsOpen { get; private set; }

        /// <summary>Página de opciones de primera persona.</summary>
        public UltimoRefugio.FirstPerson.FirstPersonMenu FirstPerson { get; set; }

        /// <summary>El coche en el que se va ya es el personal.</summary>
        public bool RidingOwnCar { get; set; }

        /// <summary>Ya hay un coche personal (asignar otro lo sustituye).</summary>
        public bool HasOwnCar { get; set; }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            _screen = _page = Screen.Main;
            _pending = null;
            _nav.Reset();
            _hold.Reset();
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
            switch (_screen)
            {
                case Screen.FirstPerson:
                    if (!FirstPerson.Update()) _screen = _page;
                    return MenuChoice.None;
                case Screen.Confirm: return UpdateConfirm();
                case Screen.Controls:
                    GameMenuView.DrawHelp();
                    if (Panel.Cancelled || Panel.Accepted || Pointer.ClickAnywhere()) _screen = _page;
                    return MenuChoice.None;
                default: return UpdateMain();
            }
        }

        private MenuRow[] Rows => _screen == Screen.More ? MenuRows.HelpPage
            : MenuRows.Main(Game.Player.Character.IsInVehicle(), RidingOwnCar, HasOwnCar);

        private void Open(Screen page)
        {
            var from = _screen;
            _screen = _page = page;
            // Al volver, el foco queda en «Ayuda».
            _nav.Reset();
            if (from == Screen.More) _nav.Select(System.Array.FindIndex(Rows, row => row.Choice == MenuChoice.Help));
        }

        private MenuChoice UpdateMain()
        {
            var rows = Rows;
            _nav.Clamp(rows.Length);
            _nav.Navigate(rows.Length);
            for (int i = 0; i < rows.Length; i++)
            {
                var zone = GameMenuView.RowRect(i, rows.Length);
                if (Pointer.Hover(zone) || Pointer.Click(zone)) _nav.Select(i);
            }
            GameMenuView.DrawMain(rows, _nav.Selected, _screen == Screen.More);
            if (Panel.Cancelled)
            {
                if (_screen == Screen.More) Open(Screen.Main);
                else Toggle();
                return MenuChoice.None;
            }
            if (!Panel.Accepted) return MenuChoice.None;
            var row = rows[_nav.Selected];
            if (row.Choice == MenuChoice.Help) Open(Screen.More);
            else if (row.Choice == MenuChoice.Back) Open(Screen.Main);
            else if (row.Choice == MenuChoice.Controls) _screen = Screen.Controls;
            else if (row.Choice == MenuChoice.FirstPerson) { _screen = Screen.FirstPerson; FirstPerson.Open(); }
            else if (row.ConfirmText != null)
            {
                _pending = row;
                _screen = Screen.Confirm;
                _hold.Reset();
            }
            else
            {
                Toggle();
                return row.Choice;
            }
            return MenuChoice.None;
        }

        private MenuChoice UpdateConfirm()
        {
            var box = GameMenuView.ConfirmRect;
            bool down = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, (int)GTA.Control.FrontendAccept)
                || Pointer.HeldOver(box.X, box.Y, box.Width, box.Height);
            bool done = _hold.Update(down);
            GameMenuView.DrawConfirm(_pending, _hold.Progress);
            if (Panel.Cancelled)
            {
                _screen = _page;
                return MenuChoice.None;
            }
            if (!done) return MenuChoice.None;
            var choice = _pending.Choice;
            Toggle();
            return choice;
        }
    }
}
