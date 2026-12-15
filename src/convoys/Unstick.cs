using GTA;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    /// <summary>Camión parado: marcha atrás recta (girando se cruza el remolque) y otro intento.</summary>
    internal sealed class Unstick
    {
        private const int StoppedMs = 5000, ReverseMs = 2500;

        private int _stoppedSince, _backingUntil;

        /// <summary>Intentos seguidos sin volver a rodar.</summary>
        public int Tries { get; private set; }

        public bool Backing => _backingUntil != 0;

        /// <returns>Verdadero cuando toca volver a dar el destino.</returns>
        public bool Update(Ped driver, Vehicle truck)
        {
            int now = Game.GameTime;
            if (Backing)
            {
                if (now < _backingUntil) return false;
                _backingUntil = _stoppedSince = 0;
                return true;
            }
            if (truck.Speed > 2f)
            {
                _stoppedSince = 0;
                if (truck.Speed > 5f) Tries = 0;
                return false;
            }
            if (_stoppedSince == 0) _stoppedSince = now;
            if (now - _stoppedSince >= StoppedMs) Back(driver, truck);
            return false;
        }

        public void Back(Ped driver, Vehicle truck)
        {
            // Más de dos marchas atrás seguidas solo lo empeoran: se sigue contando sin darlas.
            if (++Tries <= 2)
                Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, driver, truck, 3, ReverseMs);
            _backingUntil = Game.GameTime + ReverseMs;
        }
    }
}
