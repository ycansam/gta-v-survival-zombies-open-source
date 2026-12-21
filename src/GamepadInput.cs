using UltimoRefugio.Config;
using GTA;

namespace UltimoRefugio
{
    internal enum PadAction { None, Interact, Refuge, ClaimCar, DogCall }

    /// <summary>
    /// Cruceta derecha: actuar al pulsar, o (si hay una acción de mantener válida en ese punto) fijar o mejorar el refugio
    /// al mantener 1,5 s; en ese caso el toque corto actúa al soltar.
    /// </summary>
    internal sealed class GamepadInput
    {
        private const int HoldMs = 1500;
        private int _pressedAt;
        private bool _held;
        private bool _holdMode;
        private PadAction _holdAction;

        /// <summary>Avance de 0 a 1 del mantenido en curso (0 si no hay).</summary>
        public float Progress => _pressedAt != 0 && _holdMode && !_held
            ? System.Math.Min(1f, (Game.GameTime - _pressedAt) / (float)HoldMs) : 0f;

        /// <param name="holdAvailable">Si ahora mismo mantener tiene efecto (refugio fijable o mejorable).</param>
        public PadAction Read(bool holdAvailable) => Read(holdAvailable ? PadAction.Refuge : PadAction.None);

        /// <param name="hold">Acción que se devuelve al completar el mantenido; None si mantener no tiene efecto ahora.</param>
        public PadAction Read(PadAction hold)
        {
            bool holdAvailable = hold != PadAction.None;
            // Con teclado el mismo control es la E, que ya llega como tecla.
            if (Game.LastInputMethod != InputMethod.GamePad)
            {
                Reset();
                return PadAction.None;
            }
            if (Game.IsControlPressed(Controls.PadInteract))
            {
                if (_pressedAt == 0)
                {
                    _pressedAt = Game.GameTime;
                    _holdMode = holdAvailable;
                    _holdAction = hold;
                    if (!_holdMode)
                    {
                        _held = true;
                        return PadAction.Interact;
                    }
                }
                // Si cambia el accionable ganador a mitad del mantenido, se anula (ni dispara ni cuenta como toque).
                if (_holdMode && !_held && hold != _holdAction) _held = true;
                if (_held || !_holdMode || Game.GameTime - _pressedAt < HoldMs) return PadAction.None;
                _held = true;
                return _holdAction;
            }
            bool tapped = _pressedAt != 0 && !_held && _holdMode;
            Reset();
            return tapped ? PadAction.Interact : PadAction.None;
        }

        private void Reset()
        {
            _pressedAt = 0;
            _held = false;
            _holdMode = false;
        }
    }
}
