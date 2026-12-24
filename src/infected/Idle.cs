using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>Lo que hace un infectado sin presa: esperar clavado o vagar por donde sea.</summary>
    internal sealed class Idle
    {
        private int _next, _deadline;
        private bool _returning;
        private Vector3 _home;
        private float _speed;

        public Idle(bool dormant) => Dormant = dormant;

        /// <summary>Quieto en su sitio hasta detectar a alguien; entonces arranca corriendo.</summary>
        public bool Dormant { get; }

        public void Reset()
        {
            _next = 0;
            _returning = false;
        }

        /// <summary>Vuelve a su sitio y no vaga hasta llegar.</summary>
        public void Return(Ped ped, Vector3 home, float speed)
        {
            _home = home;
            _speed = speed;
            _deadline = Game.GameTime + (int)(ped.Position.DistanceTo(home) * PursuitSettings.ReturnMsPerMeter) + PursuitSettings.ReturnMarginMs;
            _returning = true;
            Head(ped);
        }

        private void Head(Ped ped)
        {
            _next = Game.GameTime + PursuitSettings.ReturnRetryMs;
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, _home.X, _home.Y, _home.Z, _speed, -1, 1.5f, 0, 0f);
        }

        /// <returns>Verdadero en el momento en que la vuelta termina (llega o se le acaba el plazo).</returns>
        public bool Update(Ped ped)
        {
            if (_returning)
            {
                if (ped.Position.DistanceTo2D(_home) < PursuitSettings.ReturnArrive || Game.GameTime >= _deadline)
                {
                    Reset();
                    return true;
                }
                if (Game.GameTime >= _next && ped.Speed < 0.3f) Head(ped);
                return false;
            }
            if (Game.GameTime < _next) return false;
            if (Dormant)
            {
                _next = Game.GameTime + 60000;
                Function.Call(Hash.TASK_STAND_STILL, ped, 60000);
                return false;
            }
            _next = Game.GameTime + Spawn.Next(6000, 15000);
            // Cualquier rumbo y cualquier sitio: aceras, calzada o solares.
            var to = Spawn.Around(ped.Position, 8f, 30f);
            if (!Spawn.Ground(to, out Vector3 ground)) return false;
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, ground.X, ground.Y, ground.Z, 1f, -1, 1f, 0, 0f);
            return false;
        }
    }
}
