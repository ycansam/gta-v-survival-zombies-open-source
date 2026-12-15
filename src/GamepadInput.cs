using UltimoRefugio.Config;
using GTA;

namespace UltimoRefugio
{
    internal enum PadAction { None, Interact, Refuge, Save }

    /// <summary>Cruceta derecha: actuar o refugio. Mantener la izquierda: guardar.</summary>
    internal sealed class GamepadInput
    {
        private const int HoldMs = 1500;
        private int _pressedAt;
        private bool _held;
        private int _savePressedAt;
        private bool _saved;

        public PadAction Read()
        {
            // Con teclado el mismo control es la E, que ya llega como tecla.
            if (Game.LastInputMethod != InputMethod.GamePad)
            {
                _pressedAt = 0;
                return PadAction.None;
            }
            if (HeldSave()) return PadAction.Save;
            if (Game.IsControlPressed(Controls.PadInteract))
            {
                if (_pressedAt == 0) _pressedAt = Game.GameTime;
                if (_held || Game.GameTime - _pressedAt < HoldMs) return PadAction.None;
                _held = true;
                return PadAction.Refuge;
            }
            bool tapped = _pressedAt != 0 && !_held;
            _pressedAt = 0;
            _held = false;
            return tapped ? PadAction.Interact : PadAction.None;
        }

        private bool HeldSave()
        {
            // La cruceta izquierda es un control distinto a pie y en vehículo.
            if (!Game.IsControlPressed(Controls.PadSaveOnFoot) && !Game.IsControlPressed(Controls.PadSaveInCar))
            {
                _savePressedAt = 0;
                _saved = false;
                return false;
            }
            if (_savePressedAt == 0) _savePressedAt = Game.GameTime;
            if (_saved || Game.GameTime - _savePressedAt < HoldMs) return false;
            _saved = true;
            return true;
        }
    }
}
