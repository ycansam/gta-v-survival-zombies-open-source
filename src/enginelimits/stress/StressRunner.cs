using System;
using System.Collections.Generic;
using System.IO;
using GTA;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Ui;

namespace UltimoRefugio.EngineLimits.Stress
{
    /// <summary>
    /// Prueba de estrés: personajes, objetos y vehículos por escalones, midiendo cada uno y parando antes de romper.
    /// Deja una línea por medida en <c>estres.csv</c>, con una antes y otra después de limpiar.
    /// </summary>
    internal sealed class StressRunner
    {
        private const int BaselineMs = 10000, SettleMs = 10000, MeasureMs = 30000, ModelMs = 8000;
        private const int CreatesPerFrame = 5, DeletesPerFrame = 30, FailedCreations = 20;

        private enum Phase { Idle, Before, Ramp, Settle, Measure, Cleanup, After }

        private readonly string _path;
        private readonly StressSpawner _spawner = new StressSpawner();
        private readonly StressRules _rules = new StressRules();
        private readonly FrameStats _frames = new FrameStats();
        private Queue<int> _targets = new Queue<int>();
        private Phase _phase;
        private StressKind _kind;
        private int _target, _since, _failed;
        private string _reason = "";

        public StressRunner(string csv) { _path = csv; }

        public bool Running => _phase != Phase.Idle;

        public void Start(Ped player)
        {
            _spawner.Origin(player.Position);
            _kind = StressKind.Peds;
            _rules.Baseline(LimitsStatus.Current);
            _reason = "";
            Enter(Phase.Before);
            StuckLog.Trace("[estres] empieza " + CapsSettings.Label);
        }

        /// <summary>Deja de subir y limpia; queda apuntado el motivo.</summary>
        public void Stop(string reason)
        {
            if (!Running || _phase == Phase.Cleanup || _phase == Phase.After) return;
            Record("parada", reason);
            _kind = StressKind.Vehicles;
            Enter(Phase.Cleanup);
        }

        /// <summary>Borra todo de golpe: al recargar o descartar la partida.</summary>
        public void Abort()
        {
            if (!Running) return;
            _spawner.Delete(int.MaxValue);
            _phase = Phase.Idle;
        }

        public void Draw()
        {
            if (!Running) return;
            UiKit.Text($"Prueba de estrés: {Name(_kind)} {_phase} objetivo {_target} · creados {_spawner.Count} · {Game.LastFrameTime * 1000f:0} ms",
                640f, 40f, 0.36f, UiTheme.Accent, GTA.UI.Alignment.Center);
        }

        public void Update(Ped player)
        {
            if (!Running) return;
            _frames.Add(Game.LastFrameTime * 1000f);
            int elapsed = Game.GameTime - _since;
            switch (_phase)
            {
                case Phase.Before:
                    if (elapsed < BaselineMs) return;
                    Record("antes", "");
                    Plan();
                    break;
                case Phase.Ramp: Ramp(elapsed); break;
                case Phase.Settle:
                    if (elapsed >= SettleMs) Enter(Phase.Measure);
                    break;
                case Phase.Measure:
                    if (elapsed < MeasureMs) return;
                    string reason = Check(_frames.Percentile(99));
                    Record("medida", reason ?? "");
                    if (reason == null) Next();
                    else Finish(reason);
                    break;
                case Phase.Cleanup:
                    if (!_spawner.Delete(DeletesPerFrame)) return;
                    if (_kind == StressKind.Vehicles) Enter(Phase.After);
                    else { _kind++; Plan(); }
                    break;
                case Phase.After:
                    if (elapsed < BaselineMs) return;
                    Record("despues", _reason);
                    _phase = Phase.Idle;
                    Notices.Warn("Prueba de estrés terminada: mira estres.csv.");
                    break;
            }
        }

        private void Enter(Phase phase)
        {
            _phase = phase;
            _since = Game.GameTime;
            _frames.Reset();
            _failed = 0;
        }

        private void Plan()
        {
            var (used, capacity) = Pool(_kind);
            string max = _kind == StressKind.Peds ? "estres_peds_max" : _kind == StressKind.Props ? "estres_objetos_max" : "estres_vehiculos_max";
            _targets = new Queue<int>(StressPlan.Targets(_kind, used, capacity, CapsSettings.Get(max)));
            Next();
        }

        private void Next()
        {
            if (_targets.Count == 0) { Enter(Phase.Cleanup); return; }
            _target = _targets.Dequeue();
            Enter(Phase.Ramp);
        }

        private void Ramp(int elapsed)
        {
            if (!StressSpawner.Ready(_kind))
            {
                if (elapsed > ModelMs) Finish("el modelo no carga");
                return;
            }
            for (int i = 0; i < CreatesPerFrame; i++)
            {
                if (Pool(_kind).Used >= _target) { Enter(Phase.Settle); return; }
                string reason = Check(0f);
                if (reason == null && !_spawner.Create(_kind) && ++_failed >= FailedCreations) reason = "el juego no crea más";
                if (reason == null) continue;
                Record("parada", reason);
                Finish(reason);
                return;
            }
        }

        /// <summary>Se deja esta clase y se pasa a la siguiente después de limpiar.</summary>
        private void Finish(string reason)
        {
            _reason = Name(_kind) + ": " + reason;
            StuckLog.Trace("[estres] " + _reason);
            _targets.Clear();
            Enter(Phase.Cleanup);
        }

        private string Check(float p99) => _rules.Reason(LimitsStatus.Current, p99,
            World.PedCount + World.VehicleCount + World.PropCount, Math.Min(CapsSettings.Get("entidades_total"), CapsSettings.HandleCeiling));

        private static (int Used, int Capacity) Pool(StressKind kind) =>
            kind == StressKind.Peds ? (World.PedCount, World.PedCapacity)
            : kind == StressKind.Props ? (World.PropCount, World.PropCapacity) : (World.VehicleCount, World.VehicleCapacity);

        private static string Name(StressKind kind) => kind == StressKind.Peds ? "peds" : kind == StressKind.Props ? "objetos" : "vehiculos";

        private void Record(string phase, string reason)
        {
            var snapshot = LimitsStatus.Current;
            long ram;
            using (var process = System.Diagnostics.Process.GetCurrentProcess()) ram = process.PrivateMemorySize64 >> 20;
            var row = new StressRow
            {
                Time = DateTime.Now, Label = CapsSettings.Label,
                Plugin = snapshot == null ? "sin plugin" : LimitsText.State(snapshot.State),
                Kind = Name(_kind), Phase = phase, Reason = reason, Target = _target, Created = _spawner.Count,
                Peds = World.PedCount, PedCapacity = World.PedCapacity,
                Vehicles = World.VehicleCount, VehicleCapacity = World.VehicleCapacity,
                Props = World.PropCount, PropCapacity = World.PropCapacity,
                Mean = _frames.Mean, P95 = _frames.Percentile(95), P99 = _frames.Percentile(99), Max = _frames.Max,
                RamMb = ram, VramMb = snapshot == null ? 0 : (long)(snapshot.VramUsed >> 20),
            };
            try
            {
                if (!File.Exists(_path)) File.WriteAllText(_path, StressRow.Header + Environment.NewLine);
                File.AppendAllText(_path, row.Csv() + Environment.NewLine);
            }
            catch (IOException) { }
        }
    }
}
