using System.Windows.Forms;
using GTA;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Mantener una tecla un tiempo (teclado): avance de 0 a 1 y un único aviso al completarse.</summary>
    internal sealed class KeyHold
    {
        private readonly Keys _key;
        private readonly int _ms;
        private int _since;
        private bool _fired;

        public KeyHold(Keys key, int ms)
        {
            _key = key;
            _ms = ms;
        }

        public float Progress => _since == 0 || _fired ? 0f : System.Math.Min(1f, (Game.GameTime - _since) / (float)_ms);

        /// <summary>Verdadero una sola vez cuando se completa el mantenido; <paramref name="enabled"/> falso lo reinicia.</summary>
        public bool Read(bool enabled)
        {
            if (!enabled || !Game.IsKeyPressed(_key))
            {
                _since = 0;
                _fired = false;
                return false;
            }
            if (_since == 0) _since = Game.GameTime;
            if (_fired || Game.GameTime - _since < _ms) return false;
            _fired = true;
            return true;
        }
    }
}
