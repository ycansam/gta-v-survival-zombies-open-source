using GTA;
using GTA.Native;

namespace UltimoRefugio.Character.FirstPerson
{
    /// <summary>Sacudidas cortas de la cámara: impacto, un resto de mareo y el leve vaivén del esprint.</summary>
    internal sealed class CameraImpact
    {
        private const int ImpactMs = 220, DazeMs = 450;
        private int _impactEnd, _dazeEnd;
        private float _daze;
        private bool _impact, _sprint;

        private bool Busy => _impactEnd != 0 || _dazeEnd != 0;

        public void Hit(string shake, float amplitude, float daze)
        {
            if (amplitude <= 0f) return;
            Play(shake, amplitude);
            _impact = true;
            _sprint = false;
            _impactEnd = Game.GameTime + ImpactMs;
            _daze = daze;
            _dazeEnd = 0;
        }

        public void Update(bool sprinting, float sprintAmplitude)
        {
            int now = Game.GameTime;
            if (_impactEnd != 0 && now >= _impactEnd)
            {
                _impactEnd = 0;
                if (_daze > 0f) { Play("DRUNK_SHAKE", _daze); _dazeEnd = now + DazeMs; }
                else Stop();
            }
            else if (_dazeEnd != 0 && now >= _dazeEnd) { _dazeEnd = 0; Stop(); }
            if (Busy) return;
            bool want = sprinting && sprintAmplitude > 0f;
            if (want == _sprint) return;
            if (want) { Play("FOLLOW_RUN_SHAKE", sprintAmplitude); _sprint = true; _impact = true; }
            else Stop();
        }

        /// <summary>Solo para las sacudidas propias: las del juego no se tocan.</summary>
        public void Stop()
        {
            if (_impact) Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, true);
            _impact = _sprint = false;
            _impactEnd = _dazeEnd = 0;
        }

        private static void Play(string shake, float amplitude)
        {
            Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, true);
            Function.Call(Hash.SHAKE_GAMEPLAY_CAM, shake, amplitude);
        }
    }
}
