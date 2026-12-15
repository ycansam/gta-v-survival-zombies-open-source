using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>Levanta la ciudad poco a poco: un edificio por vuelta.</summary>
    internal sealed class TownBuilder
    {
        private const int ModelWaitMs = 6000, MaxDefers = 20, ReplayPerStep = 10;

        private readonly TownFrame _frame;
        private readonly Action<PlacedLot> _placed;
        private readonly Action<string> _log;
        private readonly LotSurvey _survey;
        private readonly TownMemory _memory;
        private readonly Vector3 _town;
        private readonly Queue<(Lot Lot, int Number, int Defers)> _waiting;
        private readonly List<Model> _models;
        private readonly List<Prop> _props = new List<Prop>();
        private readonly int _giveUpAt;

        public List<Prop> Lookouts { get; } = new List<Prop>();

        public TownBuilder(IReadOnlyList<Lot> lots, TownFrame frame, Action<PlacedLot> placed, Action<string> log,
            IEnumerable<Footprint> blocked, TownMemory memory, Vector3 town)
        {
            _frame = frame;
            _placed = placed;
            _memory = memory;
            _town = town;
            _log = log;
            _survey = new LotSurvey(frame);
            _survey.Block(blocked);
            _waiting = new Queue<(Lot, int, int)>(lots.Select((l, i) => (l, i + 1, 0)));
            // Las medidas solo se conocen con el modelo cargado.
            _models = lots.SelectMany(l => l.Plan.Pieces).Select(p => p.Model).Distinct()
                .Select(n => new Model(n)).Where(m => m.IsValid).ToList();
            foreach (var model in _models) model.Request();
            _giveUpAt = Game.GameTime + ModelWaitMs;
        }

        // El edificio esencial al que se le está buscando otro hueco.
        private (Lot Lot, int Number)? _seeking;
        private int _cursor;

        public bool Done => _waiting.Count == 0 && _seeking == null;

        public void Step()
        {
            if (Done || !_models.All(m => m.IsLoaded) && Game.GameTime < _giveUpAt) return;
            // Lo ya decidido se levanta de golpe; medir un sitio nuevo, de uno en uno.
            for (int i = 0; i < ReplayPerStep && !Done; i++)
                if (!Next()) break;
            if (Done) foreach (var model in _models) model.MarkAsNoLongerNeeded();
        }

        /// <returns>Falso cuando toca parar hasta la siguiente vuelta.</returns>
        private bool Next()
        {
            if (_seeking is var (wanted, order))
            {
                Seek(wanted, order);
                return false;
            }
            var (lot, number, defers) = _waiting.Dequeue();
            var key = TownMemory.Key(_town, lot);
            if (_memory.TryGet(key, out var saved))
            {
                if (!(saved is var (at, heading))) return true;
                var again = _survey.Again(lot, at, heading);
                if (_survey.Occupied(again)) _waiting.Enqueue((lot, number, defers));
                else Raise(again);
                return true;
            }
            var verdict = _survey.Fit(lot, out var placed, out var note);
            if (verdict == Verdict.Defer && defers < MaxDefers) _waiting.Enqueue((lot, number, defers + 1));
            else
            {
                _log($"{number}|{lot.Plan.Name}|{verdict}|{note}");
                if (verdict != Verdict.Ok && verdict != Verdict.Defer && Essential(lot))
                {
                    _seeking = (lot, number);
                    _cursor = 0;
                    return false;
                }
                if (verdict == Verdict.Ok) Raise(placed);
                // Un coche aparcado o el jugador no cuentan: otra vez se volverá a probar.
                if (verdict != Verdict.Defer && verdict != Verdict.Vehicle) _memory.Keep(key, placed);
            }
            return false;
        }

        // Sin jefe o sin puestos la ciudad no sirve.
        private static bool Essential(Lot lot) =>
            lot.Plan.Posts.Any(p => p.Role == Role.Leader || p.Role == Role.Vendor);

        private void Seek(Lot lot, int number)
        {
            var verdict = _survey.Elsewhere(lot, ref _cursor, out var placed);
            if (verdict == Verdict.Defer) return;
            _seeking = null;
            _log($"{number}|{lot.Plan.Name}|{verdict}|otro sitio"
                + (placed == null ? "" : $" {placed.At.X:0};{placed.At.Y:0}"));
            if (placed != null) Raise(placed);
            _memory.Keep(TownMemory.Key(_town, lot), placed);
        }

        private void Raise(PlacedLot placed)
        {
            _props.AddRange(PieceSpawner.Raise(placed, _frame, Lookouts));
            _survey.Take(placed);
            _placed(placed);
        }

        public void Demolish()
        {
            foreach (var prop in _props.Where(p => p.Exists())) prop.Delete();
            _props.Clear();
            Lookouts.Clear();
            _waiting.Clear();
            _seeking = null;
        }
    }
}
