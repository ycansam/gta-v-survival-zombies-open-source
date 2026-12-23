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
    internal sealed partial class Convoy
    {
        private const float Lead = 120f;

        private readonly Vector3[] _route;
        private const float Outside = 25f;
        private int _next, _step = 1, _stopEnds;
        private float _end = float.MaxValue;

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

        /// <summary>Las 6 primeras letras del nombre: para enlazar líneas de los logs.</summary>
        public string Tag => Name.Substring(0, 6);

        /// <summary>Identifica a este transporte entre los demás.</summary>
        public string Name { get; private set; } = System.Guid.NewGuid().ToString("N");

        public enum Phase { None, Unloading, Loading }
        public enum Change { None, Unloaded, Left }

        public Phase Stop { get; private set; }
        public bool Stopped => Stop == Phase.Unloading || Stop == Phase.Loading;

        /// <summary>Milisegundos que le quedan a la parada.</summary>
        public int StopLeftMs => Stopped ? Math.Max(0, _stopEnds - Game.GameTime) : 0;

        /// <summary>Hasta dónde llega el plan: si es el último tramo y acaba en un refugio, se queda fuera.</summary>
        public float End => Plan == null ? 0f : Math.Min(Plan.Length, _end);

        /// <summary>Lo que le queda por vender.</summary>
        public int Stock { get; set; }
        public Vector3 At { get; set; }
        public Vector3 Target => _route[_next];

        /// <summary>Va hacia el último punto de su ruta: su próxima parada es una entrega.</summary>
        public bool Final => AtEnd && !Dockless;

        /// <summary>Va hacia un extremo de su ruta.</summary>
        public bool AtEnd => _next + _step < 0 || _next + _step >= _route.Length;

        /// <summary>Ese extremo no tiene muelle: se carga y descarga solo en muelles, así que pasa de largo y da la vuelta sin parar.</summary>
        public bool Dockless { get; set; }

        /// <summary>Si ese extremo tiene algún muelle válido (también para los convoyes lejanos, sin cuerpo).</summary>
        public static System.Func<int, int, bool> HasDock { get; set; }

        /// <summary>Metros que le faltan para su destino.</summary>
        public float Remaining => Plan != null ? Math.Max(0f, End - Progress) : At.DistanceTo2D(Target);

        /// <summary>Muelle donde va a parar (nulo si el destino no tiene o no está libre).</summary>
        public Dock Dock { get; set; }
        public Dock PendingDock { get; set; }
        /// <summary>El plan hacia el muelle ya sale completo (el camión está dentro de la zona de entrada): no se le añade la guía.</summary>
        public bool PendingDockDone { get; set; }
        /// <summary>El muelle del que sale el plan que se está calculando: su guía de salida abre la ruta.</summary>
        public Dock PendingExit { get; set; }
        public int DockSkip { get; set; }
        public bool DockChecked { get; set; }

        /// <summary>Qué ruta recorre y en qué extremo está su destino (0 inicio, 1 final).</summary>
        public int RouteIndex => System.Array.IndexOf(ConvoySettings.Routes, _route);
        public int Extremo => _next == 0 ? 0 : 1;

        /// <summary>Metros que le faltan hasta donde para: el muelle o, sin él, antes de la puerta del asentamiento.</summary>
        public float StopRemaining => Plan == null ? At.DistanceTo2D(Target)
            : Math.Max(0f, (Dock != null ? End : End - ConvoySettings.ArriveRadius) - Progress);

        /// <summary>Velocidad máxima al acercarse a su parada: frena para llegar a ella casi parado.</summary>
        /// <summary>Zona de parada: basta quedar a tantos metros de su punto; el camión frena una vez, sin ajustar adelante y atrás.</summary>
        public const float StopTolerance = 12f;

        public float ApproachCap => !Final || Plan == null || StopRemaining >= 120f ? ConvoySettings.Speed
            : Math.Min(ConvoySettings.Speed, Math.Max(1.5f, (float)Math.Sqrt(1.6f * Math.Max(0f, StopRemaining - (StopTolerance - 2f)))));

        /// <summary>El destino está ocupado por otro transporte: espera fuera.</summary>
        public bool Queued { get; set; }
        public bool QueueHeld { get; set; }

        /// <summary>Vigilante de inmovilidad: dónde estaba y desde cuándo.</summary>
        public Vector3 WatchAt { get; set; }
        public int WatchSince { get; set; }

        /// <summary>Cuánto frena lo que hay en su camino cuando va sin cuerpo (se recalcula cada medio segundo).</summary>
        public float VirtualScale { get; set; } = 1f;
        public int ScaleAt { get; set; }

        /// <summary>Número del tramo en curso (para variar la ruta de cada viaje).</summary>
        public int Leg => _next;
        public ConvoyBody Body { get; set; }
        public bool Wrecked { get; set; }
        /// <summary>Próxima comprobación de que camión y conductor siguen coherentes.</summary>
        public int CheckAt { get; set; }

        /// <summary>Camino por carretera hasta <see cref="Target"/>; nulo si aún no hay GPS.</summary>
        public Corridor Plan { get; private set; }
        public float Progress { get; private set; }
        public int PlanVersion { get; private set; }
        public Task<List<Vector3>> Pending { get; set; }
        public int PendingVersion { get; set; }
        public int NextPlan { get; set; }

        /// <summary>A dónde mirar ahora: un trecho más adelante por su camino.</summary>
        public Vector3 Aim => Stopped ? At
            : Plan != null ? Plan.PointAt(Math.Min(End, Progress + Lead)) : Target;

        /// <summary>Por qué, estando cerca, aún no ha aparecido.</summary>
        public string Waiting { get; set; }

        public string State => Wrecked ? "destruido" : Queued ? "esperando órdenes de refugio" : Stopped ? (Stop == Phase.Unloading ? "parado: descargando" : "parado: cargando") : Body != null ? "a la vista"
            : Waiting != null ? "esperando: " + Waiting : Plan != null ? "en ruta" : "en ruta (sin GPS)";

        public void SetPlan(Corridor plan, int version, Func<Vector3, bool> restricted = null)
        {
            Plan = plan;
            PlanVersion = version;
            Progress = plan.Along(At, out _);
            _end = float.MaxValue;
            // Va a parar a descargar: no hace falta entrar en un refugio, se queda en su puerta.
            // Con muelle el plan acaba en su parada; sin él, se queda en la puerta del asentamiento.
            if (Final && Dock == null) _end = BeforeRefuge(plan, restricted);
        }

        private float BeforeRefuge(Corridor plan, Func<Vector3, bool> restricted)
        {
            bool outside = false;
            for (float s = Math.Max(0f, Progress); s <= plan.Length; s += 10f)
            {
                var at = plan.PointAt(s);
                bool inside = SafeZones.Contains(at, Outside) || restricted != null && restricted(at);
                if (!inside) outside = true;
                else if (outside) return Math.Max(Progress + 5f, s - 10f + ConvoySettings.ArriveRadius);
            }
            return float.MaxValue;
        }

        public void Arrived()
        {
            if (AtEnd)
            {
                bool deliver = !Dockless && (HasDock == null || HasDock(RouteIndex, Extremo));
                _step = -_step;
                if (deliver)
                {
                    Stop = Phase.Unloading;
                    _stopEnds = Game.GameTime + ConvoySettings.StopMs;
                }
                else
                {
                    // Sin muelle no hay entrega: da la vuelta alejándose del asentamiento.
                    var away = At - Target;
                    away.Z = 0f;
                    if (away.Length() > 1f) Onward = away.Normalized;
                    Dockless = false;
                }
                ExitDock = deliver ? Dock : null;
                Dock = null;
                DockSkip = 0;
            }
            Diagnostics.StuckLog.Add(At, $"[{Tag}] llega a {_route[_next].X:0},{_route[_next].Y:0} (tramo {_next}, {(Stop == Phase.None ? "punto intermedio" : "entrega")}, cuerpo {(Body != null ? "sí" : "no")})");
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

        /// <summary>Descarta la ruta actual para que el GPS calcule otra.</summary>
        public void Retire() => PlanVersion = -1;

        /// <summary>Los cortes han cambiado pero no tocan su ruta: sigue con ella.</summary>
        public void Acknowledge(int version) => PlanVersion = version;

        /// <summary>Acaba de tomar cuerpo en ese punto de la ruta: el avance sigue desde ahí.</summary>
        public void Seat(Vector3 road, float s)
        {
            At = road;
            if (Plan != null) Progress = s;
        }

        /// <summary>Metros de la ruta donde se ha puesto al aparecer.</summary>
        public float SeatAt { get; set; }

        /// <summary>Sentido en el que debe seguir de frente: la nueva ruta no puede empezar volviendo atrás.</summary>
        public Vector3? Onward { get; set; }

        /// <summary>El muelle del que sale: el plan arranca en su punto de salida, el mismo cuyo camino se comprobó sin giro en U.</summary>
        public Dock ExitDock { get; set; }

        /// <summary>Hacia dónde mira el camión, si tiene cuerpo y no está parado.</summary>
        public Vector3? Heading { get; set; }

        /// <summary>Con cuerpo: el punto es donde está el camión.</summary>
        public void Follow(Vector3 position)
        {
            At = position;
            if (Plan == null || Stopped) return;
            // Solo cerca de donde iba: una ruta que pasa cerca de sí misma no lo confunde.
            float s = Plan.Along(position, Progress - 60f, Progress + 200f, out float lateral);
            // Muy fuera de su camino: se vuelve a calcular desde aquí.
            if (lateral > 150f)
            {
                Plan = null;
                NextPlan = 0;
                return;
            }
            Progress = Math.Max(Progress, s);
            // Las entregas las para el cuerpo en su punto de parada (Traffic); los puntos intermedios, al pasar.
            if (!Final && Progress >= End - ConvoySettings.ArriveRadius) Arrived();
        }

        /// <summary>Avance sin cuerpo.</summary>
        public void Advance(float metres)
        {
            if (Stopped) return;
            if (Plan != null)
            {
                Progress += metres;
                if (Progress >= End - 10f)
                {
                    At = Plan.PointAt(End);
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
