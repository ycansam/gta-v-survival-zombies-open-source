using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Items;
using UltimoRefugio.Search;
using UltimoRefugio.Spawning;
using UltimoRefugio.Stories;
using UltimoRefugio.Vehicles;

namespace UltimoRefugio.Events.Supply
{
    /// <summary>De vez en cuando aparece en una carretera cercana un suceso con suministros: caduca.</summary>
    internal sealed class SupplyEvents
    {
        private const string Crate = "prop_box_ammo03a";
        private const float Reach = 2f, MinDistance = 150f, MaxDistance = 320f, RebuildRadius = 150f;

        private readonly StoryLedger _stories;
        private Prop _crate;
        private Vehicle _wreck;
        private Blip _blip;
        private SlotInventory _box;
        private SupplyKind _kind;
        private SupplyCrateRecord _saved;
        private int _nextAt, _expiresAt;

        public SupplyEvents(StoryLedger stories) => _stories = stories;

        /// <summary>Lo que falta para el siguiente: así cargar la partida no trae un suceso gratis.</summary>
        public string SaveLine => "suceso=" + Math.Max(0, (_nextAt - Game.GameTime) / 1000);

        /// <summary>La caja que haya sin vaciar, con lo que le queda dentro.</summary>
        public string CrateLine
        {
            get
            {
                var record = _crate != null && _crate.Exists() && _box != null ? Photo() : _saved;
                if (record == null) return "sucesocaja=";
                record.SecondsLeft = Math.Max(0, (_expiresAt - Game.GameTime) / 1000);
                return "sucesocaja=" + record.Write();
            }
        }

        public void Load(IEnumerable<string> entries, IEnumerable<string> crate)
        {
            Clear();
            _saved = crate.Select(e => SupplyCrateRecord.Read(e, SupplyCatalog.All.Length)).FirstOrDefault(r => r != null);
            if (_saved != null) _expiresAt = Game.GameTime + _saved.SecondsLeft * 1000;
            int left = entries.Select(e => int.TryParse(e, out int s) ? s : -1).FirstOrDefault(s => s >= 0);
            _nextAt = left > 0 ? Game.GameTime + left * 1000 : 0;
        }

        public void Update(Ped player)
        {
            if (_saved != null) { Rebuild(player.Position); return; }
            float every = LootTuning.Get("sucesos");
            if (every <= 0f) return;
            int wait = (int)(SupplyCatalog.EverySeconds * 1000 * every);
            if (_nextAt == 0) _nextAt = Game.GameTime + wait;
            if (_crate != null)
            {
                bool far = _crate.Position.DistanceTo(player.Position) > 60f;
                if (!_crate.Exists() || Game.GameTime >= _expiresAt && far) Clear();
                return;
            }
            if (Game.GameTime < _nextAt || SafeZones.Contains(player.Position)) return;
            if (Spawn_(player.Position)) _nextAt = Game.GameTime + wait;
            else _nextAt = Game.GameTime + 30000;
        }

        public (string Text, Vector3 At) Prompt(Ped player) => !Near(player) ? (null, Vector3.Zero)
            : ($"Pulsa ~INPUT_CONTEXT~ para registrar: {_kind.Name.ToLowerInvariant()}", _crate.Position + new Vector3(0f, 0f, 0.8f));

        public bool Use(Ped player, StorageMenu menu, SearchSession search)
        {
            if (!Near(player)) return false;
            var crate = _crate;
            var box = _box;
            string name = _kind.Name;
            var at = crate.Position;
            search.Begin(player, new SearchRequest
            {
                Title = "Registrando los suministros", At = at, Kind = SearchKind.Crate,
                Valid = () => crate.Exists() && _box == box,
                Done = () => menu.Open(new Containers.ContainerSource(name, at), box, null),
            });
            return true;
        }

        public void Clear()
        {
            if (_blip != null && _blip.Exists()) _blip.Delete();
            if (_crate != null && _crate.Exists()) _crate.Delete();
            if (_wreck != null && _wreck.Exists()) _wreck.MarkAsNoLongerNeeded();
            _blip = null;
            _crate = null;
            _wreck = null;
            _box = null;
            _saved = null;
        }

        private bool Near(Ped player) => _crate != null && _crate.Exists() && !player.IsInVehicle()
            && _crate.Position.DistanceTo(player.Position) < Reach;

        private bool Spawn_(Vector3 player)
        {
            double angle = Spawn.Range(0f, 6.28f);
            float distance = Spawn.Range(MinDistance, MaxDistance);
            var near = player + new Vector3((float)Math.Cos(angle) * distance, (float)Math.Sin(angle) * distance, 0f);
            if (!Spawn.Road(near, out var road, out float heading) || SafeZones.Contains(road)) return false;
            _kind = SupplyCatalog.All[Spawn.Next(0, SupplyCatalog.All.Length)];
            if (!Spawn.Ground(road + new Vector3(3f, 0f, 0f), out var spot) || spot == Vector3.Zero) spot = road;
            if (!Place(spot, road + new Vector3(-2f, 0f, 0.5f), heading)) return false;
            _box = Fill(_kind);
            _expiresAt = Game.GameTime + SupplyCatalog.LifeSeconds * 1000;
            UltimoRefugio.Ui.Notices.Info("La radio habla de algo: " + _kind.Name.ToLowerInvariant() + ".");
            return true;
        }

        private bool Place(Vector3 spot, Vector3 wreckAt, float heading)
        {
            _crate = Spawn.Prop(Crate, spot, heading);
            if (_crate == null) return false;
            if (_kind.Vehicle != null && Enum.TryParse(_kind.Vehicle, out VehicleHash model))
            {
                _wreck = World.CreateVehicle(new Model(model), wreckAt, heading + 25f);
                if (_wreck != null) { _wreck.EngineHealth = 0f; _wreck.IsDriveable = false; _wreck.PlaceOnGround(); }
            }
            _blip = _crate.AddBlip();
            _blip.Color = BlipColor.Yellow;
            _blip.Name = _kind.Name;
            return true;
        }

        // La caja guardada se levanta al acercarse; si caduca antes, se olvida.
        private void Rebuild(Vector3 player)
        {
            var at = new Vector3(_saved.X, _saved.Y, _saved.Z);
            float distance = at.DistanceTo(player);
            if (distance > RebuildRadius)
            {
                if (Game.GameTime >= _expiresAt) _saved = null;
                return;
            }
            _kind = SupplyCatalog.All[_saved.Kind];
            // Junto a la carcasa, como al aparecer.
            if (!Place(at, at + new Vector3(-5f, 0f, 0.5f), _saved.Heading)) return;
            _box = _saved.Box;
            _saved = null;
        }

        private SupplyCrateRecord Photo() => new SupplyCrateRecord
        {
            Kind = SupplyCatalog.All.ToList().IndexOf(_kind), X = _crate.Position.X, Y = _crate.Position.Y, Z = _crate.Position.Z,
            Heading = _crate.Heading, Box = _box,
        };

        private SlotInventory Fill(SupplyKind kind)
        {
            var box = new SlotInventory(12, 120f);
            var roller = new LootRoller(() => Spawn.Range(0f, 1f));
            int rare = 0;
            for (int i = (int)Math.Round(LootTuning.Rolls(kind.Rolls) * LootTuning.Get("botin_sucesos")); i > 0; i--)
                if (roller.Roll(kind.Place, kind.Quality) is ItemStack stack && (!RareLedger.IsRare(stack) || rare++ < 2)) box.TryAdd(stack);
            if (Spawn.Next(0, 100) < kind.UniquePercent && _stories.Claim(Spawn.Next(0, 1000)) is string unique)
                box.TryAdd(new ItemStack(ItemCatalog.Get(unique)));
            return box;
        }
    }
}
