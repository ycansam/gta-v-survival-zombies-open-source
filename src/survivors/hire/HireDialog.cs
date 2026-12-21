using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Refuges;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Survivors.Hire
{
    /// <summary>
    /// Diálogo de contratar y despedir con el desplegable de la interfaz. Contratar muestra el coste en materiales y solo deja
    /// si se tiene (mochila + coche); despedir pide confirmación. Mientras está abierto tiene el foco: nada más actúa.
    /// </summary>
    internal sealed class HireDialog
    {
        private const float CloseDistance = 6f;
        private enum Mode { None, Hire, Manage, Confirm }

        private readonly DropdownMenu _menu = new DropdownMenu();
        private readonly MaterialLedger _ledger;
        private readonly Func<Ped, bool> _hire;
        private readonly Action<Member> _dismiss;
        private Mode _mode;
        private Ped _ped;
        private Member _member;
        private (string Id, int Count)[] _cost;
        private int _noHireUntil;

        /// <param name="hire">Ejecuta el alta (saca al defensor del puesto y lo une); falso si no pudo.</param>
        /// <param name="dismiss">Ejecuta el despido.</param>
        public HireDialog(MaterialLedger ledger, Func<Ped, bool> hire, Action<Member> dismiss)
        {
            _ledger = ledger;
            _hire = hire;
            _dismiss = dismiss;
        }

        public bool IsOpen => _mode != Mode.None;

        /// <summary>Se llama al despedir a alguien: no se puede contratar a nadie hasta que pase el enfriamiento.</summary>
        public void StartCooldown() => _noHireUntil = Game.GameTime + HireCost.RehireCooldownMs;

        public void OpenHire(Ped candidate)
        {
            _ped = candidate;
            _cost = HireCost.Companion;
            _mode = Mode.Hire;
            Show();
        }

        public void OpenManage(Member member, Ped ped)
        {
            _ped = ped;
            _member = member;
            _mode = Mode.Manage;
            Show();
        }

        /// <summary>Procesa la entrada y dibuja. Se llama cada fotograma.</summary>
        public void Update(Ped player)
        {
            if (_mode == Mode.None) return;
            if (_ped == null || !_ped.Exists() || _ped.IsDead || _ped.Position.DistanceTo(player.Position) > CloseDistance) { Close(); return; }
            if (_mode == Mode.Hire) HirePanel.Draw("Para contratar", _ledger.Check(_cost));
            if (!_menu.IsOpen) { Close(); return; }
            var choice = _menu.Update();
            if (!_menu.IsOpen) { _mode = Mode.None; return; }
            if (choice == null || !choice.Enabled) return;
            switch (choice.Id)
            {
                case "hire": Hire(); break;
                case "dismiss":
                    _mode = Mode.Confirm;
                    Show();
                    break;
                case "yes": _dismiss(_member); Close(); break;
                default: Close(); break;
            }
        }

        private void Hire()
        {
            if (_hire(_ped)) Close();
            else Show();
        }

        private List<DropdownOption> HireOptions()
        {
            string reason = Game.GameTime < _noHireUntil ? "Acabas de despedir a alguien: espera un poco."
                : !_ledger.CanPay(_cost) ? "Faltan materiales." : null;
            return new List<DropdownOption>
            {
                new DropdownOption { Id = "hire", Text = "Contratar", Reason = reason },
                new DropdownOption { Id = "cancel", Text = "Cancelar" },
            };
        }

        // El desplegable se ancla junto a la persona en pantalla; sin posición, al centro.
        private void Show()
        {
            var x = new OutputArgument();
            var y = new OutputArgument();
            var at = _ped.Position + new Vector3(0f, 0f, 0.5f);
            float sx = 640f, sy = 300f;
            if (Function.Call<bool>(Hash.GET_SCREEN_COORD_FROM_WORLD_COORD, at.X, at.Y, at.Z, x, y))
            {
                sx = x.GetResult<float>() * 1280f;
                sy = y.GetResult<float>() * 720f;
            }
            _menu.Open(Title(), Options(), sx, sy, 0f);
        }

        private string Title() => _mode == Mode.Hire ? "Contratar a un superviviente"
            : _mode == Mode.Confirm ? "¿Despedir a " + _member.Name + "?" : _member.Name;

        private List<DropdownOption> Options() => _mode == Mode.Hire ? HireOptions()
            : _mode == Mode.Confirm ? new List<DropdownOption>
            {
                new DropdownOption { Id = "yes", Text = "Aceptar" },
                new DropdownOption { Id = "cancel", Text = "Cancelar" },
            }
            : new List<DropdownOption>
            {
                new DropdownOption { Id = "dismiss", Text = "Despedir" },
                new DropdownOption { Id = "cancel", Text = "Cancelar" },
            };

        private void Close()
        {
            _menu.Close();
            _mode = Mode.None;
            _ped = null;
            _member = null;
        }
    }
}
