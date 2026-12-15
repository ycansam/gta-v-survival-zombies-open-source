using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Convoys
{
    /// <summary>Un transporte en su ruta; sin cuerpo es solo un punto que avanza por la carretera.</summary>
    internal sealed class Convoy
    {
        private const float Lead = 120f;

        private readonly Vector3[] _route;
        private int _next, _step = 1, _stopEnds;

        public Convoy(Vector3[] route, Cargo cargo)
        {
            _route = route;
            Cargo = cargo;
            Stock = cargo.Stall == null ? 0 : ConvoySettings.Stock;
            // Empieza en un punto cualquiera de su ruta.
            int leg = Spawn.Next(0, route.Length - 1);
            _next = leg + 1;
            At = route[leg] + (route[_next] - route[leg]) * Spawn.Range(0f, 1f);
        }

        public Cargo Cargo { get; }

        public enum Phase { None, Unloading, Loading }
        public enum Change { None, Unloaded, Left }

        public Phase Stop { get; private set; }
        public bool Stopped => Stop != Phase.None;

        /// <summary>Lo que le queda por vender.</summary>
        public int Stock { get; set; }
        public Vector3 At { get; set; }
        public Vector3 Target => _route[_next];
        public ConvoyBody Body { get; set; }
        public bool Wrecked { get; set; }

        /// <summary>Camino por carretera hasta <see cref="Target"/>; nulo si aún no hay GPS.</summary>
        public Corridor Plan { get; private set; }
        public float Progress { get; private set; }
        public int PlanVersion { get; private set; }
        public Task<List<Vector3>> Pending { get; set; }
        public int PendingVersion { get; set; }
        public int NextPlan { get; set; }

        /// <summary>A dónde mirar ahora: un trecho más adelante por su camino.</summary>
        public Vector3 Aim => Stopped ? At : Plan != null ? Plan.PointAt(Math.Min(Plan.Length, Progress + Lead)) : Target;

        /// <summary>Por qué, estando cerca, aún no ha aparecido.</summary>
        public string Waiting { get; set; }

        public string State => Wrecked ? "destruido" : Stopped ? (Stop == Phase.Unloading ? "parado: descargando" : "parado: cargando") : Body != null ? "a la vista"
            : Waiting != null ? "esperando: " + Waiting : Plan != null ? "en ruta" : "en ruta (sin GPS)";

        public void SetPlan(Corridor plan, int version)
        {
            Plan = plan;
            PlanVersion = version;
            Progress = plan.Along(At, out _);
        }

        public void Arrived()
        {
            if (_next + _step < 0 || _next + _step >= _route.Length)
            {
                _step = -_step;
                Stop = Phase.Unloading;
                _stopEnds = Game.GameTime + ConvoySettings.StopMs;
            }
            _next += _step;
            Plan = null;
            NextPlan = 0;
        }

        /// <summary>Descarga, carga y sale; avisa de cada cambio.</summary>
        public Change Tick()
        {
            if (!Stopped || Game.GameTime < _stopEnds) return Change.None;
            if (Stop == Phase.Unloading)
            {
                Stop = Phase.Loading;
                _stopEnds = Game.GameTime + ConvoySettings.StopMs;
                Stock = Cargo.Stall == null ? 0 : ConvoySettings.Stock;
                return Change.Unloaded;
            }
            Stop = Phase.None;
            return Change.Left;
        }

        /// <summary>Con cuerpo: el punto es donde está el camión.</summary>
        public void Follow(Vector3 position)
        {
            At = position;
            if (Plan == null || Stopped) return;
            float s = Plan.Along(position, out float lateral);
            // Muy fuera de su camino: se vuelve a calcular desde aquí.
            if (lateral > 150f)
            {
                Plan = null;
                NextPlan = 0;
                return;
            }
            Progress = Math.Max(Progress, s);
            if (Progress >= Plan.Length - ConvoySettings.ArriveRadius) Arrived();
        }

        /// <summary>Avance sin cuerpo.</summary>
        public void Advance(float metres)
        {
            if (Stopped) return;
            if (Plan != null)
            {
                Progress += metres;
                if (Progress >= Plan.Length - 10f)
                {
                    At = Plan.PointAt(Plan.Length);
                    Arrived();
                }
                else At = Plan.PointAt(Progress);
                return;
            }
            var way = Target - At;
            float left = way.Length();
            if (left <= metres)
            {
                At = Target;
                Arrived();
            }
            else At += way * (metres / left);
        }
    }
}
