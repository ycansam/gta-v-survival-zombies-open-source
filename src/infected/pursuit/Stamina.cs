using UltimoRefugio.Config;

namespace UltimoRefugio.Infected
{
    /// <summary>Tras mucho correr detrás de alguien aflojan un rato.</summary>
    internal sealed class Stamina
    {
        private readonly int _spreadMs;
        private int _since = -1, _tiredUntil;

        /// <param name="spreadMs">Desfase propio: no se cansan todos a la vez.</param>
        public Stamina(int spreadMs) => _spreadMs = spreadMs;

        /// <returns>Verdadero mientras está cansado.</returns>
        public bool Update(int now, bool running, float distance)
        {
            if (PursuitSettings.TireAfterMs <= 0) return false;
            if (_tiredUntil != 0)
            {
                if (now < _tiredUntil) return true;
                _tiredUntil = 0;
                _since = -1;
            }
            if (!running || distance <= PursuitSettings.TireNear)
            {
                _since = -1;
                return false;
            }
            if (_since < 0) _since = now;
            if (now - _since < PursuitSettings.TireAfterMs + _spreadMs) return false;
            _tiredUntil = now + PursuitSettings.TiredMs;
            return true;
        }
    }
}
