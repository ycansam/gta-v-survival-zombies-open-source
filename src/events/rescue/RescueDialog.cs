using System.Collections.Generic;
using GTA;
using GTA.Math;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Events.Rescue
{
    internal enum RescueChoice { None, Escort, Rob }

    /// <summary>Qué hacer con quien pedía ayuda: llevarlo a un refugio o robarle.</summary>
    internal sealed class RescueDialog
    {
        private const float CloseDistance = 6f;
        private readonly DropdownMenu _menu = new DropdownMenu();
        private Ped _ped;

        public bool IsOpen => _ped != null;

        public void Open(Ped ped, string shelter)
        {
            _ped = ped;
            if (!UiKit.Project(ped.Position + new Vector3(0f, 0f, 0.5f), out float x, out float y))
            {
                x = 640f;
                y = 300f;
            }
            _menu.Open("Superviviente", new List<DropdownOption>
            {
                new DropdownOption { Id = "escort", Text = "Llevar al refugio", Reason = shelter == null ? "No hay ningún refugio." : null },
                new DropdownOption { Id = "rob", Text = "Robarle" },
                new DropdownOption { Id = "cancel", Text = "Cancelar" },
            }, x, y, 0f);
        }

        /// <summary>Procesa la entrada y dibuja. Se llama cada fotograma.</summary>
        public RescueChoice Update(Ped player)
        {
            if (!IsOpen) return RescueChoice.None;
            if (!_ped.Exists() || _ped.IsDead || _ped.Position.DistanceTo(player.Position) > CloseDistance || !_menu.IsOpen)
            {
                Close();
                return RescueChoice.None;
            }
            var choice = _menu.Update();
            if (!_menu.IsOpen) { _ped = null; return RescueChoice.None; }
            if (choice == null || !choice.Enabled) return RescueChoice.None;
            Close();
            return choice.Id == "escort" ? RescueChoice.Escort : choice.Id == "rob" ? RescueChoice.Rob : RescueChoice.None;
        }

        public void Close()
        {
            _menu.Close();
            _ped = null;
        }
    }
}
