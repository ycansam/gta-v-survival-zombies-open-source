using System;
using GTA;
using GTA.Native;

namespace UltimoRefugio.FirstPerson
{
    /// <summary>
    /// Único que sacude la cámara. El juego solo admite una sacudida a la vez: un impacto corto tapa a la
    /// sacudida de fondo (pulso, heridas, asfalto) y al acabar vuelve.
    /// </summary>
    internal sealed class CameraShaker
    {
        private const int ImpactMs = 220, DazeMs = 450;
        private string _playing;
        private float _amplitude, _daze;
        private int _impactEnd, _dazeEnd;

        public void Impact(string shake, float amplitude, float daze = 0f)
        {
            if (amplitude <= 0f) return;
            Play(shake, amplitude);
            _impactEnd = Game.GameTime + ImpactMs;
            _daze = daze;
            _dazeEnd = 0;
        }

        public void Update(string background, float amplitude, float smoothing, float seconds)
        {
            int now = Game.GameTime;
            if (_impactEnd != 0)
            {
                if (now < _impactEnd) return;
                _impactEnd = 0;
                if (_daze > 0f) { Play("DRUNK_SHAKE", _daze); _dazeEnd = now + DazeMs; return; }
            }
            if (_dazeEnd != 0)
            {
                if (now < _dazeEnd) return;
                _dazeEnd = 0;
            }
            if (amplitude <= 0.001f)
            {
                // Se apaga en rampa, no de golpe.
                if (_playing == null || _amplitude <= 0.01f) { Stop(); return; }
                background = _playing;
                amplitude = 0f;
            }
            if (_playing != background || !Function.Call<bool>(Hash.IS_GAMEPLAY_CAM_SHAKING))
            {
                Play(background, amplitude);
                return;
            }
            _amplitude += (amplitude - _amplitude) * Math.Min(1f, seconds * (10f - 8f * smoothing));
            Function.Call(Hash.SET_GAMEPLAY_CAM_SHAKE_AMPLITUDE, _amplitude);
        }

        /// <summary>Solo para las sacudidas propias: las del juego no se tocan.</summary>
        public void Stop()
        {
            if (_playing != null) Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, true);
            _playing = null;
            _impactEnd = _dazeEnd = 0;
        }

        private void Play(string shake, float amplitude)
        {
            Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, true);
            Function.Call(Hash.SHAKE_GAMEPLAY_CAM, shake, amplitude);
            _playing = shake;
            _amplitude = amplitude;
        }
    }
}
