using GTA;

namespace UltimoRefugio.Convoys
{
    /// <summary>Detecta el choque: iba rodando o lleva rato parado, no hay nada a la vista delante y no avanza.</summary>
    internal sealed class Bump
    {
        private const float Fast = 3f, Stalled = 0.8f, FreeMin = 8f;
        private const int DropMs = 1200, StallMs = 2500, CoolMs = 5000, GraceMs = 1500, ShowMs = 3000;

        private int _fastAt, _slowSince, _cool, _at;
        private readonly int _armedAt = Game.GameTime + GraceMs;

        public int Count { get; private set; }

        public bool Recent => _at != 0 && Game.GameTime - _at < ShowMs;

        public bool Hit(float speed, float freeAhead)
        {
            int now = Game.GameTime;
            if (speed >= Fast) _fastAt = now;
            if (speed >= Stalled) _slowSince = 0;
            else if (_slowSince == 0) _slowSince = now;
            if (now < _armedAt || now < _cool || freeAhead <= FreeMin || speed >= Stalled) return false;
            bool dropped = _fastAt != 0 && now - _fastAt <= DropMs;
            bool stalled = _slowSince != 0 && now - _slowSince >= StallMs;
            if (!dropped && !stalled) return false;
            _cool = now + CoolMs;
            _at = now;
            _slowSince = 0;
            Count++;
            return true;
        }
    }
}
