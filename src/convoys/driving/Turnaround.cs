using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    internal enum TurnResult { Running, Done, Failed }

    /// <summary>
    /// Media vuelta con remolque: mira el suelo de alrededor, planea una maniobra de avances y marcha atrás y la
    /// ejecuta conduciendo a mano. Si algo no sale como estaba previsto, vuelve a planear desde donde está.
    /// </summary>
    internal sealed class Turnaround
    {
        private const float Stride = 2.5f, Deviation = 2.6f, AngleOff = 0.5f;
        private const int MaxReplans = 6, TotalMs = 70000;

        private enum Phase { Scan, Plan, Drive }

        private readonly Vehicle _truck, _trailer;
        private readonly Wheel _wheel;
        private readonly TurnGrid _grid;
        private readonly TurnPlanner.Body _body;
        private readonly float _axleBehind, _floor;
        private Phase _phase;
        private Task<List<TurnPlanner.Step>> _task;
        private List<TurnPlanner.Step> _steps;
        private int _index, _replans, _since;
        private float _walked, _gx, _gy, _gTheta;
        private int _lastDir;
        private float _along = float.NaN;

        /// <summary>Rodear un obstáculo hacia delante, en vez de dar la vuelta.</summary>
        public bool Bypass { get; private set; }

        public Turnaround(Vehicle truck, Vehicle trailer, Probe probe)
        {
            _truck = truck;
            _trailer = trailer;
            _floor = probe.Floor;
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, truck.Model.Hash, min, max);
            var lo = min.GetResult<Vector3>();
            var hi = max.GetResult<Vector3>();
            float rear = 1.0f;
            _axleBehind = Math.Max(0.5f, -lo.Y - rear);
            float front = hi.Y + _axleBehind;
            float trailerLength = 0f, trailerHalf = 1.4f;
            if (trailer != null)
            {
                Function.Call(Hash.GET_MODEL_DIMENSIONS, trailer.Model.Hash, min, max);
                trailerLength = max.GetResult<Vector3>().Y - min.GetResult<Vector3>().Y;
                trailerHalf = (max.GetResult<Vector3>().X - min.GetResult<Vector3>().X) / 2f + 0.15f;
            }
            _body = new TurnPlanner.Body
            {
                Wheelbase = Math.Max(3.5f, front - 1.2f), Front = front + 0.2f, Rear = rear, Half = (hi.X - lo.X) / 2f + 0.15f,
                TrailerLength = trailerLength, TrailerHalf = trailerHalf, KingToAxle = Math.Max(3f, trailerLength * 0.72f)
            };
            _wheel = new Wheel(truck, _body.Wheelbase, _axleBehind);
            _grid = new TurnGrid(truck, trailer);
        }

        public string Why { get; private set; }
        public string Tag { get; set; } = "";

        private void Note(string text) => Diagnostics.StuckLog.Add(_truck.Position, $"[{Tag}] giro: {text}");

        public void Begin(Corridor route, float s, bool bypass = false)
        {
            Bypass = bypass;
            _replans = 0;
            _since = Game.GameTime;
            _wheel.Stop();
            if (bypass) Ahead(route, s);
            else Aim(route, s);
            Note($"empieza ({(bypass ? "rodeo planeado" : "media vuelta")}) en s={s:0}, meta {_gx:0},{_gy:0} rumbo {_gTheta * 180f / (float)Math.PI:0}°");
            StartScan();
        }

        public void Cancel() => _wheel.Stop();

        /// <summary>Un tick; mientras maniobra la conducción del juego no manda.</summary>
        public TurnResult Update(Corridor route, float s)
        {
            if (Game.GameTime - _since > TotalMs) return Fail("sin tiempo");
            if (route == null) return Fail("sin ruta");
            switch (_phase)
            {
                case Phase.Scan:
                    _wheel.Stop();
                    if (_grid.Scan(_floor)) StartPlan();
                    Why = "mirando el suelo";
                    return TurnResult.Running;
                case Phase.Plan:
                    _wheel.Stop();
                    Why = "planeando";
                    if (!_task.IsCompleted) return TurnResult.Running;
                    _steps = _task.Status == TaskStatus.RanToCompletion ? _task.Result : null;
                    _task = null;
                    if (_steps == null || _steps.Count == 0) return Fail("sin espacio para girar");
                    Note($"plan de {_steps.Count} maniobras (replanteos {_replans})");
                    _index = 0;
                    _walked = 0f;
                    _phase = Phase.Drive;
                    return TurnResult.Running;
                default:
                    return Execute();
            }
        }

        private TurnResult Execute()
        {
            if (_index >= _steps.Count)
            {
                _wheel.Stop();
                Note($"terminado en {(Game.GameTime - _since) / 1000f:0.0} s, {_replans} replanteos");
                return TurnResult.Done;
            }
            var step = _steps[_index];
            Why = $"maniobra {_index + 1}/{_steps.Count} {(step.Dir > 0 ? "adelante" : "atrás")}";
            // Cambio de marcha: primero parar del todo.
            if (_lastDir != 0 && step.Dir != _lastDir && Math.Abs(_wheel.Velocity) > 0.15f)
            {
                _wheel.Drive(0, 0f);
                return TurnResult.Running;
            }
            _lastDir = step.Dir;
            _walked += Math.Abs(_wheel.Drive(step.Dir, step.Steer));
            // Pide marcha y no avanza: se vuelve a planear en vez de seguir empujando.
            if (_wheel.Stuck)
            {
                Note($"no avanza en la maniobra {_index + 1}/{_steps.Count} (replanteo {_replans + 1})");
                return ++_replans > MaxReplans ? Fail("no avanza") : Replan();
            }
            if (_walked < Stride) return TurnResult.Running;
            _walked = 0f;
            _index++;
            if (!Off(step)) return TurnResult.Running;
            Note($"se desvía de lo previsto tras la maniobra {_index}/{_steps.Count} (replanteo {_replans + 1})");
            return ++_replans > MaxReplans ? Fail("la maniobra no sale") : Replan();
        }

        // Si ha acabado lejos de lo previsto, se vuelve a planear desde donde está.
        private bool Off(TurnPlanner.Step step)
        {
            var axle = Axle();
            float dx = axle.X - step.X, dy = axle.Y - step.Y;
            var forward = _truck.ForwardVector;
            float theta = (float)Math.Atan2(forward.Y, forward.X);
            return dx * dx + dy * dy > Deviation * Deviation || Math.Abs(TurnPlanner.Wrap(theta - step.Theta)) > AngleOff;
        }

        private TurnResult Replan()
        {
            _wheel.Stop();
            StartPlan();
            return TurnResult.Running;
        }

        private void StartScan()
        {
            _grid.Begin(_truck.Position, _truck.Position.Z - _floor);
            _phase = Phase.Scan;
        }

        private void StartPlan()
        {
            var axle = Axle();
            var forward = _truck.ForwardVector;
            float theta = (float)Math.Atan2(forward.Y, forward.X);
            float psi = theta;
            if (_trailer != null && _trailer.Exists()) psi = (float)Math.Atan2(_trailer.ForwardVector.Y, _trailer.ForwardVector.X);
            _grid.Free(axle.X, axle.Y, theta, -_body.Rear, _body.Front, _body.Half);
            _grid.Free(axle.X, axle.Y, psi, -_body.TrailerLength, -0.5f, _body.TrailerHalf);
            var planner = new TurnPlanner(_grid.Blocked, _body);
            float gx = _gx, gy = _gy, gTheta = _gTheta;
            _lastDir = 0;
            float along = _along;
            _task = Task.Run(() => planner.Plan(axle.X, axle.Y, theta, psi, gx, gy, gTheta, 1, along));
            _phase = Phase.Plan;
        }

        // Rodeo: la meta es la ruta unos metros por delante del obstáculo, con su rumbo.
        private void Ahead(Corridor route, float s)
        {
            var p = route.PointAt(s + 22f);
            var q = route.PointAt(s + 34f);
            _gx = p.X;
            _gy = p.Y;
            _gTheta = (float)Math.Atan2(q.Y - p.Y, q.X - p.X);
            _along = -4f;
        }

        // La salida: la ruta en el punto donde está, con su rumbo.
        private void Aim(Corridor route, float s)
        {
            var p = route.PointAt(s);
            var q = route.PointAt(s + 12f);
            _gx = p.X;
            _gy = p.Y;
            _gTheta = (float)Math.Atan2(q.Y - p.Y, q.X - p.X);
            _along = float.NaN;
        }

        private Vector3 Axle()
        {
            var forward = _truck.ForwardVector;
            return _truck.Position - new Vector3(forward.X, forward.Y, 0f) * _axleBehind;
        }

        private TurnResult Fail(string why)
        {
            Why = why;
            Note($"falla: {why} tras {(Game.GameTime - _since) / 1000f:0.0} s, {_replans} replanteos");
            _wheel.Stop();
            return TurnResult.Failed;
        }
    }
}
