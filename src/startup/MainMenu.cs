using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Menus;
using UltimoRefugio.Saves;

namespace UltimoRefugio.Startup
{
    internal enum MainChoice { None, Continue, Load, New, Exit }

    /// <summary>Menú principal: continuar, nueva partida, lista de partidas (cargar, duplicar, borrar), controles y salir.</summary>
    internal sealed class MainMenu
    {
        private enum Screen { Main, Slots, Actions, ConfirmDelete, Controls }

        private readonly SaveSlots _slots;
        private readonly HoldConfirm _hold = new HoldConfirm();
        private Screen _screen;
        private List<SlotInfo> _list = new List<SlotInfo>();
        private List<MenuItem> _slotItems = new List<MenuItem>();
        private List<MenuItem> _main = new List<MenuItem>();
        private int _mainSel, _slotSel, _slotTop, _actionSel;

        public MainMenu(SaveSlots slots) => _slots = slots;

        /// <summary>Número de la partida elegida (al devolver Continue o Load).</summary>
        public int Slot { get; private set; }

        public void Open()
        {
            _screen = Screen.Main;
            Refresh();
            _mainSel = _main[0].Enabled ? 0 : 1;
        }

        private void Refresh()
        {
            // A igual fecha manda la que se sigue jugando, no su copia fija.
            _list = _slots.List().OrderByDescending(s => s.Modified).ThenBy(s => s.Kept).ToList();
            bool any = _list.Count > 0;
            _main = new List<MenuItem>
            {
                new MenuItem("Continuar", any ? Describe(_list[0]) : "No hay partida guardada", any),
                new MenuItem("Nueva partida", "Crea tu personaje y empieza de cero"),
                new MenuItem("Ver partidas", any ? _list.Count + " guardadas" : "Ninguna", any),
                new MenuItem("Opciones y controles", "Teclas y mando"),
                new MenuItem("Salir al juego", "Desactiva el mod en esta sesión"),
            };
            _slotItems = _list.Select(s => new MenuItem(s.Title, Describe(s))).ToList();
            _slotSel = System.Math.Min(_slotSel, System.Math.Max(0, _list.Count - 1));
        }

        private static string Describe(SlotInfo s) =>
            $"Nivel {s.Level} · {Place(s.Position)} · {s.Hour:00}:00 · {s.Modified:dd/MM/yyyy HH:mm}";

        private static string Place(Vector3? at)
        {
            if (!at.HasValue) return "ubicación desconocida";
            string zone = Function.Call<string>(Hash.GET_NAME_OF_ZONE, at.Value.X, at.Value.Y, at.Value.Z);
            string name = string.IsNullOrEmpty(zone) ? null : Game.GetLocalizedString(zone);
            return string.IsNullOrEmpty(name) || name == "NULL" ? "Los Santos" : name;
        }

        public MainChoice Update()
        {
            switch (_screen)
            {
                case Screen.Slots: return UpdateSlots();
                case Screen.Actions: return UpdateActions();
                case Screen.ConfirmDelete: return UpdateDelete();
                case Screen.Controls:
                    MainMenuView.DrawControls();
                    if (Panel.Cancelled || Panel.Accepted) _screen = Screen.Main;
                    return MainChoice.None;
                default: return UpdateMain();
            }
        }

        private MainChoice UpdateMain()
        {
            _mainSel = MenuNav.Move(_mainSel, _main.Select(i => i.Enabled).ToList());
            MainMenuView.DrawMain(_main, _mainSel);
            if (!Panel.Accepted) return MainChoice.None;
            switch (_mainSel)
            {
                case 0:
                    Slot = _list[0].Number;
                    return MainChoice.Continue;
                case 1:
                    Slot = _slots.Create();
                    return MainChoice.New;
                case 2:
                    _screen = Screen.Slots;
                    _slotSel = _slotTop = 0;
                    break;
                case 3: _screen = Screen.Controls; break;
                default: return MainChoice.Exit;
            }
            return MainChoice.None;
        }

        private MainChoice UpdateSlots()
        {
            _slotSel = MenuNav.Move(_slotSel, _slotItems.Select(i => true).ToList());
            if (_slotSel < _slotTop) _slotTop = _slotSel;
            if (_slotSel >= _slotTop + MainMenuView.VisibleSlots) _slotTop = _slotSel - MainMenuView.VisibleSlots + 1;
            MainMenuView.DrawSlots(_slotItems, _slotSel, _slotTop);
            if (Panel.Cancelled) _screen = Screen.Main;
            else if (Panel.Accepted)
            {
                _screen = Screen.Actions;
                _actionSel = 0;
            }
            return MainChoice.None;
        }

        private MainChoice UpdateActions()
        {
            var actions = new List<MenuItem> { new MenuItem("Cargar", ""), new MenuItem("Duplicar", ""), new MenuItem("Borrar", "") };
            var slot = _list[_slotSel];
            _actionSel = MenuNav.Move(_actionSel, new List<bool> { true, true, true });
            MainMenuView.DrawActions(slot.Title, actions, _actionSel);
            if (Panel.Cancelled) _screen = Screen.Slots;
            else if (Panel.Accepted)
            {
                if (_actionSel == 0)
                {
                    Slot = slot.Number;
                    return MainChoice.Load;
                }
                if (_actionSel == 1)
                {
                    _slots.Duplicate(slot.Number);
                    Refresh();
                    _screen = Screen.Slots;
                }
                else
                {
                    _hold.Reset();
                    _screen = Screen.ConfirmDelete;
                }
            }
            return MainChoice.None;
        }

        private MainChoice UpdateDelete()
        {
            var slot = _list[_slotSel];
            bool down = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, (int)GTA.Control.FrontendAccept);
            bool done = _hold.Update(down);
            MainMenuView.DrawConfirm(slot.Title, _hold.Progress);
            if (Panel.Cancelled) _screen = Screen.Actions;
            else if (done)
            {
                _slots.Delete(slot.Number);
                Refresh();
                _screen = _list.Count == 0 ? Screen.Main : Screen.Slots;
                if (_list.Count == 0) _mainSel = 1;
            }
            return MainChoice.None;
        }
    }
}
