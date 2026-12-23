using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Containers;
using UltimoRefugio.Interiors.Registry;
using UltimoRefugio.Items;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Interiors.Loot
{
    /// <summary>
    /// Botín del interior en el que está el jugador (lo diga InteriorWatch, entre por puerta, TP o script): tras un
    /// retraso corto reparte los objetos del plan en puntos válidos, de pocos en pocos. Al salir los quita; lo cogido
    /// no vuelve a salir hasta el siguiente ciclo.
    /// </summary>
    internal sealed class InteriorLoot
    {
        public const string TagPrefix = "il|";

        private readonly WorldItems _items;
        private readonly InteriorWatch _watch;
        private readonly InteriorLootState _state;
        private readonly SpotFinder _finder;
        private readonly InteriorLootPlan _planner;
        private readonly Func<string> _siteId;
        private readonly Func<bool> _inRefuge;
        private readonly Func<LootPlace?> _sitePlace;

        private readonly List<Vector3> _placed = new List<Vector3>();
        private Queue<PlannedItem> _pending;
        private MloShape _shape;
        private string _key;
        private bool _armed;
        private int _readyAt, _nextStep;

        public InteriorLoot(WorldItems items, InteriorWatch watch, InteriorLootState state, SpotFinder finder,
            InteriorLootPlan planner, Func<string> siteId, Func<bool> inRefuge, Func<LootPlace?> sitePlace)
        {
            _items = items;
            _watch = watch;
            _state = state;
            _finder = finder;
            _planner = planner;
            _siteId = siteId;
            _inRefuge = inRefuge;
            _sitePlace = sitePlace;
            _watch.Changed += OnChanged;
            _items.Taken += OnTaken;
        }

        /// <summary>Se ha entrado en un interior con botín (lo usan los muebles registrables).</summary>
        public event Action<InteriorVisit> Entered;
        public event Action Left;

        public void Update(Ped player)
        {
            if (!_armed || Game.GameTime < _readyAt || Game.GameTime < _nextStep) return;
            _nextStep = Game.GameTime + InteriorLootSettings.StepMs;
            if (!_watch.Inside || _inRefuge()) { _armed = false; return; }
            if (_pending == null) { Begin(); return; }
            if (_pending.Count == 0) { _armed = false; return; }
            if (!PropBudget.HasRoom) return;
            Step(player);
        }

        public void Clear()
        {
            Reset();
            _armed = false;
        }

        private void OnChanged(InteriorWatch w)
        {
            Reset();
            _armed = w.Inside;
            _readyAt = Game.GameTime + InteriorLootSettings.DelayMs;
        }

        private void Reset()
        {
            _items.RemoveTagged(TagPrefix);
            _placed.Clear();
            _pending = null;
            _shape = null;
            _key = null;
            Left?.Invoke();
        }

        private void Begin()
        {
            string site = _siteId();
            _key = Sanitize(site != null ? "s_" + site : string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0}_{1:0}_{2:0}_{3:0}", _watch.Hash, _watch.Position.X, _watch.Position.Y, _watch.Position.Z));
            // En un sitio con puerta manda su tipo: una comisaría da botín policial aunque el interior sea prestado.
            InteriorLootRule rule = InteriorLootSettings.ForPlace(_sitePlace())
                ?? InteriorLootSettings.ForName(_watch.Name)
                ?? _planner.Adjust(_watch.Type, _key, InteriorLootSettings.For(_watch.Type));
            _shape = _finder.Shape(_watch.Hash);
            var rooms = _shape == null ? new List<int>() : _shape.Rooms.Where(r => r.Index > 0).Select(r => r.Index).ToList();
            if (rooms.Count == 0) rooms.Add(_watch.Room);
            InteriorLootEntry entry = _state.Enter(_key, rule.RegenMs);
            Entered?.Invoke(new InteriorVisit
            {
                Key = _key, Cycle = entry.Cycle, Handle = _watch.Handle, Quality = rule.Quality, Place = rule.Place,
                Shape = _shape, RoomName = RoomName,
            });
            // Con muebles registrables, la mitad del botín está dentro de ellos y no a la vista.
            bool furnished = _shape != null && _shape.Spots.Any(s => ContainerClassifier.Of(s.Name) != null);
            var plan = _planner.Build(_key, entry.Cycle, rule, rooms, RoomName)
                .Where(p => !entry.Taken.Contains(p.Index) && (!furnished || p.Index % 2 == 0));
            _pending = new Queue<PlannedItem>(plan);
        }

        /// <summary>Prueba hasta 6 candidatos para el objeto de turno; a los 3 intentos fallidos se descarta (no se crea).</summary>
        private void Step(Ped player)
        {
            PlannedItem item = _pending.Peek();
            var random = new Random(item.Seed ^ (item.Attempts * 104729));
            for (int c = 0; c < InteriorLootSettings.CandidatesPerStep; c++)
            {
                if (!_finder.TryFind(_watch.Handle, _shape, item, random, player.Position, _placed, out Vector3 spot)) continue;
                _items.DropTagged(item.Stack, spot, TagPrefix + _key + "|" + item.Index, true);
                _placed.Add(spot);
                _pending.Dequeue();
                return;
            }
            if (++item.Attempts >= InteriorLootSettings.AttemptsPerItem) _pending.Dequeue();
        }

        private string RoomName(int index) => _shape?.Rooms.FirstOrDefault(r => r.Index == index)?.Name;

        private void OnTaken(string tag)
        {
            if (tag == null || !tag.StartsWith(TagPrefix)) return;
            string[] parts = tag.Split('|');
            if (parts.Length == 3 && int.TryParse(parts[2], out int index)) _state.MarkTaken(parts[1], index);
        }

        private static string Sanitize(string key) => key.Replace(',', '_').Replace(':', '_').Replace('|', '_').Replace(' ', '_');
    }
}
