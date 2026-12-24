using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Memory
{
    /// <summary>
    /// Objetos creados por el mod (decorado) que el jugador ha movido: se recuerdan donde quedaron y se recrean al acercarse.
    /// </summary>
    internal sealed class MovedProps
    {
        private const int Cap = 800, SweepMs = 1000, SpawnsPerSweep = 10;
        private const float Show = 150f, Forget = 200f, Thaw = 40f, Watch = 30f, Slack = 0.2f;

        private readonly Dictionary<string, PropRecord> _records = new Dictionary<string, PropRecord>();
        private readonly Dictionary<string, Prop> _live = new Dictionary<string, Prop>();
        private readonly Dictionary<string, int> _touched = new Dictionary<string, int>();
        private int _next;

        public string SaveLine => "props=" + string.Join(",", _records.Values.Select(r => r.Serialize()));

        public int Count => _records.Count;

        public void Sync()
        {
            foreach (var pair in _live)
                if (pair.Value.Exists() && !pair.Value.IsPositionFrozen && _records.TryGetValue(pair.Key, out var record)
                    && pair.Value.Position.DistanceTo(Game.Player.Character.Position) < Forget)
                {
                    record.Position = pair.Value.Position;
                    record.Rotation = pair.Value.Rotation;
                }
        }

        public void Load(IEnumerable<string> lines)
        {
            foreach (var record in lines.Select(PropRecord.Parse).Where(r => r != null)) _records[record.Id] = record;
        }

        public void Clear()
        {
            foreach (var prop in _live.Values.Where(p => p.Exists())) prop.Delete();
            _live.Clear();
        }

        /// <summary>Quita todo lo recordado (partida nueva).</summary>
        public void Reset() { Clear(); _records.Clear(); _touched.Clear(); }

        public bool Is(Prop prop) => prop != null && _live.Values.Any(p => p.Exists() && p.Handle == prop.Handle);

        /// <summary>Un objeto ya colocado por el mod que alguien ha movido: pasa a recordarse donde está.</summary>
        public bool Has(string id) => _records.ContainsKey(id);

        public bool Adopt(Prop prop, string fixedId = null)
        {
            if (prop == null || !prop.Exists() || Is(prop)) return false;
            string id = fixedId;
            if (id == null) id = UltimoRefugio.Saves.PersistentId.New('o');
            else if (_records.ContainsKey(id)) return false;
            _records[id] = new PropRecord { Id = id, Model = prop.Model.Hash, Position = prop.Position, Rotation = prop.Rotation };
            _touched[id] = Game.GameTime;
            _live[id] = prop;
            prop.IsPersistent = true;
            Trim(id);
            return true;
        }

        public void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + SweepMs;
            foreach (var pair in _live.ToList())
            {
                var prop = pair.Value;
                if (!prop.Exists()) { _live.Remove(pair.Key); continue; }
                float d = prop.Position.DistanceTo(player.Position);
                if (d > Forget) { prop.Delete(); _live.Remove(pair.Key); continue; }
                if (d < Thaw && prop.IsPositionFrozen) prop.IsPositionFrozen = false;
                var record = _records[pair.Key];
                if (d < Watch && prop.Position.DistanceTo(record.Position) > Slack)
                {
                    record.Position = prop.Position;
                    record.Rotation = prop.Rotation;
                    _touched[pair.Key] = Game.GameTime;
                }
            }
            int made = 0;
            foreach (var record in _records.Values.Where(r => !_live.ContainsKey(r.Id)
                         && r.Position.DistanceTo(player.Position) < Show).OrderBy(r => r.Position.DistanceTo(player.Position)).ToList())
            {
                if (made >= SpawnsPerSweep || !PropBudget.HasRoom) return;
                if (record.Position.DistanceTo(player.Position) < 2f) continue;
                if (Create(record, player)) made++;
            }
        }

        public void Raise(Vector3 around, float radius)
        {
            var player = Game.Player.Character;
            foreach (var record in _records.Values.Where(r => !_live.ContainsKey(r.Id) && r.Position.DistanceTo(around) < radius)
                         .OrderBy(r => r.Position.DistanceTo(around)).ToList())
                if (PropBudget.HasRoom) Create(record, player);
        }

        private bool Create(PropRecord record, Ped player)
        {
            // Carcasas de coche antiguas (props negros): ya no se recrean.
            if (Scenario.ScenicCars.IsShell(record.Model)) return false;
            var model = new Model(record.Model);
            if (!model.IsValid || !model.Request(500)) return false;
            Diagnostics.Breadcrumb.Step("crear objeto movido " + record.Model + " en " + record.Position);
            var prop = World.CreatePropNoOffset(model, record.Position, true);
            model.MarkAsNoLongerNeeded();
            if (prop == null) return false;
            prop.IsPersistent = true;
            prop.PositionNoOffset = record.Position;
            prop.Rotation = record.Rotation;
            // Lejos no hay suelo cargado: espera quieto hasta que el jugador se acerque.
            prop.IsPositionFrozen = record.Position.DistanceTo(player.Position) > Thaw;
            _live[record.Id] = prop;
            return true;
        }

        private void Trim(string keep)
        {
            while (_records.Count > Cap)
            {
                string old = _records.Keys.Where(k => k != keep).OrderBy(k => _touched.TryGetValue(k, out int t) ? t : 0).FirstOrDefault();
                if (old == null) return;
                Diagnostics.StuckLog.Trace($"objetos movidos: tope de {Cap}, se olvida {old}");
                Diagnostics.Breadcrumb.Step("olvidar objeto movido " + old);
                _records.Remove(old);
                _touched.Remove(old);
                if (_live.TryGetValue(old, out var prop) && prop.Exists()) { prop.IsPersistent = false; prop.MarkAsNoLongerNeeded(); }
                _live.Remove(old);
            }
        }
    }
}
