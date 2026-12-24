using System;
using UltimoRefugio.Config;

namespace UltimoRefugio.Infected
{
    /// <summary>Cuánto lleva un perseguidor con la presa a otra altura sin acercarse a ella.</summary>
    internal sealed class ClimbWatch
    {
        private int _since, _apartAt;
        private float _bestGap, _bestRise;
        private bool _on;

        /// <summary>Última vez que ganó altura o recortó la diferencia.</summary>
        public int ProgressedAt { get; private set; } = -100000;

        public int StuckMs(int now) => _on ? now - _since : 0;

        public void Reset() => _on = false;

        /// <summary>Un ruido nuevo de la presa: vuelve a contar.</summary>
        public void Noise(int at)
        {
            if (_on && at > _since) _since = at;
        }

        public void Update(int now, float hunterZ, float preyZ, float flat, float speed, bool gripped)
        {
            float height = preyZ - hunterZ, gap = Math.Abs(height), rise = height > 0f ? hunterZ : -hunterZ;
            if (gripped) _on = false;
            if (_on && now - _apartAt > PursuitSettings.ClimbStaleMs) _on = false;
            bool apart = flat < PursuitSettings.ClimbFlat
                && gap > (_on ? PursuitSettings.Level : PursuitSettings.Rise)
                && (gap > flat * (_on ? PursuitSettings.SteepKeep : PursuitSettings.SteepStart) || speed < PursuitSettings.Still);
            if (!apart)
            {
                // Un tropiezo corto no borra la cuenta.
                if (_on && now - _apartAt > PursuitSettings.ClimbGraceMs) _on = false;
                return;
            }
            _apartAt = now;
            if (!_on)
            {
                _on = true;
                _since = now;
                _bestGap = gap;
                _bestRise = rise;
                return;
            }
            if (gap < _bestGap - PursuitSettings.ClimbGain || rise > _bestRise + PursuitSettings.ClimbGain)
            {
                _since = ProgressedAt = now;
                _bestGap = Math.Min(_bestGap, gap);
                _bestRise = Math.Max(_bestRise, rise);
            }
        }
    }
}
