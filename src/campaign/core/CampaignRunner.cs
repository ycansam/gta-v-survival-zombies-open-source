using System;
using System.Collections.Generic;

namespace UltimoRefugio.Campaign
{
    /// <summary>Lleva la campaña: activadores, pasos, puntos de control y paso de una misión a otra.</summary>
    internal sealed class CampaignRunner
    {
        /// <summary>A partir de esta misión (índice) el perro vuelve a estar contigo.</summary>
        public const int DogMission = 8;

        private readonly IReadOnlyList<Mission> _missions;
        private readonly IStage _stage;
        private int _step = -1;
        private bool _announced, _warned;
        private float _entered;
        private const float StuckSeconds = 480f;
        // Tras cargar no queda reparto válido; al encadenar misiones sí, y no se borra.
        private bool _fresh = true;
        private ResumeMark _entry, _pending;
        // Solo tras morir se devuelve al jugador; al cargar se queda donde guardó.
        private bool _relocate;
        private int _partial;

        public CampaignRunner(IReadOnlyList<Mission> missions, IStage stage)
        {
            _missions = missions;
            _stage = stage;
        }

        /// <summary>Hay un punto de control nuevo o ha cambiado el estado: hay que guardar.</summary>
        public event Action Changed;

        public CampaignProgress Progress { get; private set; } = new CampaignProgress();

        public bool InScene => _step >= 0 && Current.Steps[_step] is Scene;

        public Mission Current => Progress.Mission < _missions.Count ? _missions[Progress.Mission] : null;

        public int Step => _step;

        public IReadOnlyList<Mission> Missions => _missions;

        /// <summary>Último objetivo escrito hasta el paso actual (o el punto de control); nulo si aún no hay.</summary>
        public string Objective
        {
            get
            {
                if (Progress.State != CampaignState.Running || Current == null) return null;
                for (int i = System.Math.Min(_step < 0 ? Progress.Checkpoint : _step, Current.Steps.Count - 1); i >= 0; i--)
                    if (Current.Steps[i].Goal != null) return Current.Steps[i].Goal;
                return null;
            }
        }

        /// <summary>Antes del reencuentro el perro no está; fuera de la campaña, como siempre.</summary>
        public bool DogAvailable => Progress.State == CampaignState.Off || Progress.State == CampaignState.Finished
            || Progress.Mission >= DogMission;

        /// <summary>Para reaparecer: cómo empezó el paso, con lo ya hecho en él (enemigos abatidos, puntos registrados).</summary>
        public ResumeMark Mark
        {
            get
            {
                if (Progress.State != CampaignState.Running) return null;
                if (_step < 0) return _pending;
                if (_entry == null || _entry.Step != _step) return _entry;
                var now = new ResumeMark();
                _stage.Capture(now);
                _entry.Hostiles.Clear();
                _entry.Hostiles.AddRange(now.Hostiles);
                _entry.Done = Current.Steps[_step].Partial;
                return _entry;
            }
        }

        /// <summary>Lo que se guarda para cargar: el paso en curso tal como está ahora; nulo sin paso en curso.</summary>
        public ResumeMark Saved
        {
            get
            {
                if (Progress.State != CampaignState.Running) return null;
                if (_step < 0) return _pending;
                if (_entry == null || _entry.Step != _step) return null;
                var now = new ResumeMark
                {
                    Mission = _entry.Mission, Step = _step, Player = _entry.Player, Done = Current.Steps[_step].Partial,
                };
                _stage.Capture(now);
                return now;
            }
        }

        /// <summary>Tras morir: se seguirá en ese paso si es de la misión guardada y no anterior al punto de control.</summary>
        public bool Resume(ResumeMark mark)
        {
            if (!Fits(mark)) return false;
            _pending = mark;
            _relocate = true;
            return true;
        }

        private bool Fits(ResumeMark mark) => mark != null && Progress.State == CampaignState.Running
            && mark.Mission == Progress.Mission && mark.Step >= Progress.Checkpoint && mark.Step < Current.Steps.Count;

        /// <param name="saved">El paso apuntado en la partida; sin él se sigue desde el punto de control.</param>
        public void Load(CampaignProgress progress, ResumeMark saved = null)
        {
            Progress = progress;
            if (Progress.Mission >= _missions.Count && Progress.State != CampaignState.Off) Progress.State = CampaignState.Finished;
            _step = -1;
            _announced = false;
            _fresh = true;
            _entry = _pending = null;
            _relocate = false;
            if (Fits(saved)) _pending = saved;
        }

        public void Begin()
        {
            _stage.ClearCast();
            _stage.Objective(null);
            _stage.Marker(null);
            Load(new CampaignProgress { State = CampaignState.Waiting });
            Changed?.Invoke();
        }

        /// <summary>Da por cumplido el objetivo actual (o activa la misión que espera).</summary>
        public void Skip()
        {
            if (Progress.State == CampaignState.Waiting) Activate();
            else if (Progress.State != CampaignState.Running || _step < 0) return;
            else
            {
                if (Current.Steps[_step] is Scene) _stage.SceneEnd();
                Current.Steps[_step].Skip(_stage);
                Advance();
            }
        }

        public void Update()
        {
            if (Progress.State == CampaignState.Waiting) Await();
            else if (Progress.State == CampaignState.Running) Run();
        }

        private void Await()
        {
            var mission = Current;
            if (mission.Start is Spot at)
            {
                // El punto se asienta igual que el personaje que espera en él.
                var spot = _stage.Settle(at);
                if (!_announced)
                {
                    _announced = true;
                    mission.Setup?.Invoke(_stage);
                    _stage.Objective(mission.Brief);
                }
                _stage.Marker(spot);
                if (!_stage.UsePressed(spot, mission.StartPrompt, mission.StartRadius)) return;
            }
            Activate();
        }

        private void Activate()
        {
            var mission = Current;
            Progress.State = CampaignState.Running;
            Progress.Checkpoint = 0;
            _step = -1;
            _stage.Notice("Misión " + mission.Number + ": " + mission.Title);
            Changed?.Invoke();
        }

        private void Run()
        {
            if (_step < 0) { Restore(); return; }
            // Las órdenes seguidas se ejecutan en el mismo fotograma.
            for (int guard = 0; guard < 64; guard++)
            {
                var step = Current.Steps[_step];
                if (!step.Update(_stage))
                {
                    // Algo hecho dentro del paso: se guarda ya.
                    if (step.Partial != _partial) { _partial = step.Partial; Changed?.Invoke(); }
                    return;
                }
                if (!Advance()) return;
            }
            WarnIfStuck();
        }

        private void WarnIfStuck()
        {
            if (_warned || _step < 0 || _stage.Now - _entered <= StuckSeconds) return;
            var step = Current.Steps[_step];
            if (!(step is Go || step is Use || step is Search || step is Board || step is Clear || step is Tail)) return;
            _warned = true;
            _stage.Notice("¿Atascado? Menú → Saltar objetivo de la campaña");
        }

        private void Entering(int index)
        {
            var step = Current.Steps[index];
            _entered = _stage.Now;
            _warned = false;
            _partial = 0;
            _stage.Log($"paso m{Current.Number}/{index} {step.GetType().Name} \"{step.Goal}\"");
            if (step is Do) return;
            _entry = new ResumeMark { Mission = Progress.Mission, Step = index, Player = _stage.Player };
            _stage.Capture(_entry);
        }

        private bool Advance()
        {
            if (_step >= 0) _stage.Log($"cumplido m{Current.Number}/{_step} en {_stage.Now - _entered:0.0} s");
            if (++_step >= Current.Steps.Count) { Complete(); return false; }
            Enter(_step);
            return true;
        }

        // Entra en la misión por el paso donde se murió o por el último punto de control, rehaciendo antes el reparto.
        // Al cargar no se mueve al jugador: se queda donde guardó (el punto de control puede ser el destino del objetivo).
        private void Restore()
        {
            var steps = Current.Steps;
            var mark = _pending;
            _pending = null;
            int from = mark?.Step ?? (Progress.Checkpoint < steps.Count ? Progress.Checkpoint : 0);
            if (_fresh) _stage.ClearCast();
            _fresh = false;
            for (int i = 0; i < from; i++)
                if (steps[i].Replay) steps[i].Enter(_stage);
            if (mark != null)
            {
                _stage.Rebuild(mark);
                if (_relocate) _stage.Teleport(mark.Safe);
            }
            _step = from;
            Entering(from);
            // Los vehículos aún no existen: vale la marca anterior, no una nueva.
            if (mark != null) _entry = mark;
            steps[from].Enter(_stage);
            if (mark != null && mark.Done != 0)
            {
                steps[from].Recover(_stage, mark.Done);
                _partial = steps[from].Partial;
            }
        }

        private void Enter(int index)
        {
            var step = Current.Steps[index];
            if (step.Resume.HasValue) Progress.Checkpoint = index;
            Entering(index);
            step.Enter(_stage);
            // Cada paso se guarda: lo ya hecho no se vuelve a pedir al cargar.
            if (step.Resume.HasValue || !(step is Do)) Changed?.Invoke();
        }

        private void Complete()
        {
            _stage.Objective(null);
            _stage.Marker(null);
            _stage.Notice("Misión cumplida: " + Current.Title);
            _step = -1;
            _announced = false;
            Progress.Mission++;
            Progress.Checkpoint = 0;
            Progress.State = Progress.Mission >= _missions.Count ? CampaignState.Finished : CampaignState.Waiting;
            if (Progress.State == CampaignState.Finished) _stage.ClearCast();
            Changed?.Invoke();
        }
    }
}
