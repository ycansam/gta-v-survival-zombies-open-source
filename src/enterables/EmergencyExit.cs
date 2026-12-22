using GTA;
using UltimoRefugio.Config;

namespace UltimoRefugio.Enterables
{
    /// <summary>Mantener la tecla (o botón) de actuar un rato: salida de emergencia del interior cuando el ancla de salida no sirve.</summary>
    internal sealed class EmergencyExit
    {
        private int _since;

        /// <summary>Avance de 0 a 1 del mantenido en curso.</summary>
        public float Progress => _since == 0 ? 0f : System.Math.Min(1f, (Game.GameTime - _since) / (float)EnterableSettings.EmergencyHoldMs);

        /// <summary>Se llama cada fotograma; verdadero una sola vez, al completar el mantenido.</summary>
        public bool Read()
        {
            bool down = Game.IsKeyPressed(Controls.Interact)
                || (Game.LastInputMethod == InputMethod.GamePad && Game.IsControlPressed(Controls.PadInteract));
            if (!down) { _since = 0; return false; }
            if (_since == 0) _since = Game.GameTime;
            if (Game.GameTime - _since < EnterableSettings.EmergencyHoldMs) return false;
            _since = 0;
            return true;
        }

        public void Reset() => _since = 0;
    }
}
