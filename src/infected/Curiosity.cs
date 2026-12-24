using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>Ir a mirar un punto donde ha sonado algo, rondar un poco y olvidarse.</summary>
    internal sealed class Curiosity
    {
        private const int GiveUpMs = 30000, LoudGiveUpMs = 45000, LookAroundMs = 8000, HighMs = 20000;
        private const float Scatter = 5f, LoudScatter = 1.5f, Same = 8f, LoudSame = 6f, Arrived = 4f;
        private Vector3 _heard, _spot;
        private int _until;
        private bool _ordered, _looking, _loud, _high, _search;

        /// <summary>A dónde va de verdad (ya en suelo accesible).</summary>
        public Vector3 Destination { get; private set; }

        public bool Active => Game.GameTime < _until;
        /// <summary>Rastreando a quien acaba de perder de vista.</summary>
        public bool Searching => Active && _search;
        public bool Hurry { get; private set; }
        /// <summary>El punto queda en alto, sin camino.</summary>
        public bool High => _high;
        public Vector3 Spot => _heard;

        /// <param name="loud">Ruido fuerte del jugador: va con prisa, apenas se desvía y tarda más en rendirse.</param>
        /// <param name="search">Acaba de perder a su presa: rastrea donde la vio.</param>
        public void Start(Vector3 at, bool hurry, bool loud = false, bool search = false)
        {
            if (loud) hurry = true;
            if (!search && Active && at.DistanceTo(_heard) < (loud ? LoudSame : Same) && (Hurry || !hurry) && (_loud || !loud))
            {
                // Siguen llegando ruidos de ese origen: no se rinde mientras tanto.
                if (loud && !_looking) _until = Game.GameTime + LoudGiveUpMs;
                return;
            }
            _heard = at;
            _spot = Spawn.Around(at, 0f, loud ? LoudScatter : Scatter);
            _until = Game.GameTime + (search ? PursuitSettings.SearchMs : loud ? LoudGiveUpMs : GiveUpMs);
            _search = search;
            _ordered = _looking = _high = false;
            _loud = loud;
            Hurry = hurry;
        }

        public void Stop() => _until = 0;
        public void Reorder() => _ordered = false;

        /// <returns>Verdadero mientras manda la curiosidad.</returns>
        public bool Update(Ped ped, float speed)
        {
            if (!Active) return false;
            if (!_ordered)
            {
                _ordered = true;
                _looking = false;
                // Ruido en alto: la ruta va al suelo de debajo, no al tejado.
                var to = Destination = Reachable.Below(_spot, ped.Position);
                _high = !_search && to.Z < _spot.Z - 1f;
                Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, to.X, to.Y, to.Z, speed, -1, 1.5f, 0, 0f);
            }
            else if (!_looking && ped.Position.DistanceTo2D(Destination) < Arrived)
            {
                _looking = true;
                // Debajo de un ruido en alto se quedan agolpados mirando arriba 20 s.
                if (_high)
                {
                    _until = Game.GameTime + HighMs;
                    Function.Call(Hash.TASK_TURN_PED_TO_FACE_COORD, ped, _spot.X, _spot.Y, _spot.Z, -1);
                    return true;
                }
                _until = System.Math.Min(_until, Game.GameTime + (_search ? PursuitSettings.SearchLookMs : LookAroundMs));
                Function.Call(Hash.TASK_WANDER_IN_AREA, ped, _spot.X, _spot.Y, _spot.Z, 6f, 1f, 2f);
            }
            return true;
        }
    }
}
