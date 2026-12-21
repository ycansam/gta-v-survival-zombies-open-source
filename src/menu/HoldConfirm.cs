using System;
using GTA;

namespace UltimoRefugio.Menus
{
    /// <summary>Confirmación por mantenido: exige soltar primero la tecla con la que se llegó y luego mantenerla.</summary>
    internal sealed class HoldConfirm
    {
        private const int HoldMs = 1200;
        private int _since;
        private bool _armed;

        public float Progress { get; private set; }

        public void Reset()
        {
            _since = 0;
            _armed = false;
            Progress = 0f;
        }

        /// <returns>Verdadero al completarse el mantenido.</returns>
        public bool Update(bool down)
        {
            if (!down)
            {
                _armed = true;
                _since = 0;
                Progress = 0f;
                return false;
            }
            if (!_armed) return false;
            if (_since == 0) _since = Game.GameTime;
            Progress = Math.Min(1f, (Game.GameTime - _since) / (float)HoldMs);
            return Progress >= 1f;
        }
    }
}
