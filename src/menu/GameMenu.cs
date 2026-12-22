using UltimoRefugio.Config;
using UltimoRefugio.Ui;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Menus
{
    internal enum MenuChoice { None, Save, Load, Customize, NewGame, Bag, PersonalCar, DogToRefuge, LeaveInterior, Help }

    /// <summary>Menú de partida (cruceta arriba o H): acciones, confirmaciones y ayuda de controles.</summary>
    internal sealed class GameMenu
    {
        private enum Screen { Main, Confirm, Help }

        private readonly Panel _nav = new Panel();
        private readonly HoldConfirm _hold = new HoldConfirm();
        private Screen _screen;
        private MenuRow _pending;

        public bool IsOpen { get; private set; }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            _screen = Screen.Main;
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
                case Screen.Confirm: return UpdateConfirm();
                case Screen.Help:
                    GameMenuView.DrawHelp();
                    if (Panel.Cancelled || Panel.Accepted || Pointer.ClickAnywhere()) _screen = Screen.Main;
                    return MenuChoice.None;
                default: return UpdateMain();
            }
        }

        private MenuChoice UpdateMain()
        {
            _nav.Navigate(MenuRows.All.Length);
            for (int i = 0; i < MenuRows.All.Length; i++)
            {
                var zone = GameMenuView.RowRect(i);
                if (Pointer.Hover(zone) || Pointer.Click(zone)) _nav.Select(i);
            }
            GameMenuView.DrawMain(_nav.Selected);
            if (Panel.Cancelled)
            {
                Toggle();
                return MenuChoice.None;
            }
            if (!Panel.Accepted) return MenuChoice.None;
            var row = MenuRows.All[_nav.Selected];
            if (row.Choice == MenuChoice.Help) _screen = Screen.Help;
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
                _screen = Screen.Main;
                return MenuChoice.None;
            }
            if (!done) return MenuChoice.None;
            var choice = _pending.Choice;
            Toggle();
            return choice;
        }
    }
}
