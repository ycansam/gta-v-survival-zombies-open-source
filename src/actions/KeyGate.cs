using System;
using System.Collections.Generic;

namespace UltimoRefugio.Actions
{
    /// <summary>Una pulsación vale una vez: Windows repite la tecla mientras se mantiene.</summary>
    internal sealed class KeyGate
    {
        private readonly HashSet<int> _down = new HashSet<int>();
        private readonly List<int> _lost = new List<int>();

        /// <summary>Verdadero si es una pulsación nueva (o si la acción admite repetición).</summary>
        public bool Press(int key, bool repeats = false) => _down.Add(key) || repeats;

        public void Release(int key) => _down.Remove(key);

        /// <summary>Si se perdió el «soltar» (cambio de ventana), se olvida la tecla que ya no está pulsada.</summary>
        public void Sweep(Func<int, bool> isDown)
        {
            if (_down.Count == 0) return;
            _lost.Clear();
            foreach (int key in _down) if (!isDown(key)) _lost.Add(key);
            foreach (int key in _lost) _down.Remove(key);
        }
    }
}
