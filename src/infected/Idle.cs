using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>Lo que hace un infectado sin presa: esperar clavado o vagar por donde sea.</summary>
    internal sealed class Idle
    {
        private int _next;

        public Idle(bool dormant) => Dormant = dormant;

        /// <summary>Quieto en su sitio hasta detectar a alguien; entonces arranca corriendo.</summary>
        public bool Dormant { get; }

        public void Reset() => _next = 0;

        /// <summary>Vuelve caminando a su sitio y no vaga hasta pasado un rato.</summary>
        public void Return(Ped ped, Vector3 home)
        {
            // Con margen para llegar andando antes de ponerse a vagar.
            _next = Game.GameTime + System.Math.Max(25000, (int)(ped.Position.DistanceTo(home) * 1100f));
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, home.X, home.Y, home.Z, 1f, -1, 1.5f, 0, 0f);
        }

        public void Update(Ped ped)
        {
            if (Game.GameTime < _next) return;
            if (Dormant)
            {
                _next = Game.GameTime + 60000;
                Function.Call(Hash.TASK_STAND_STILL, ped, 60000);
                return;
            }
            _next = Game.GameTime + Spawn.Next(6000, 15000);
            // Cualquier rumbo y cualquier sitio: aceras, calzada o solares.
            var to = Spawn.Around(ped.Position, 8f, 30f);
            if (!Spawn.Ground(to, out Vector3 ground)) return;
            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, ground.X, ground.Y, ground.Z, 1f, -1, 1f, 0, 0f);
        }
    }
}
