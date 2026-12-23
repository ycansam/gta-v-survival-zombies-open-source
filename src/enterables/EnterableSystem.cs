using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Interiors;
using UltimoRefugio.Items;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Enterables
{
    /// <summary>
    /// Sitios entrables: casita en el radar, flecha y aviso en la puerta, interior con botín e infectados, saqueo persistente
    /// y refugio. Se apaga con `sitios_entrables=0` (y los interiores del catálogo con `interiores_online=0`).
    /// </summary>
    internal sealed class EnterableSystem
    {
        private readonly EnterableCatalog _catalog;
        private readonly EnterableState _state = new EnterableState();
        private readonly EnterableBlips _blips = new EnterableBlips();
        private readonly IplLoader _ipls = new IplLoader();
        private readonly EnterableTransit _transit;
        private readonly EnterableLoot _loot;
        private readonly HouseScanner _scanner = new HouseScanner();
        private readonly EmergencyExit _emergency = new EmergencyExit();
        private readonly DoorRelocator _doors;
        private readonly Action _moved;
        private List<EnterableSite> _close = new List<EnterableSite>();
        private int _nextDirect;
        private Vector3 _anchor;
        private int _lockUntil;
        private int _outSince;
        private bool _borrowed;

        public EnterableSystem(string interiorsCsv, WorldItems items, InteriorPopulation population, Action moved)
        {
            _catalog = new EnterableCatalog(interiorsCsv);
            string folder = System.IO.Path.GetDirectoryName(interiorsCsv) ?? "";
            _transit = new EnterableTransit(_ipls, new EnterableRooms(folder));
            _doors = new DoorRelocator(folder);
            _doors.Apply(_catalog.All);
            _loot = new EnterableLoot(items, population);
            _moved = moved;
        }

        private static bool On => Switches.On(EnterableSettings.Switch);

        public string Summary => $"[sitios] {_catalog.All.Count} entrables ({_catalog.Fixed} fijos, {_catalog.FromCatalog} del catálogo, "
            + $"{InteriorCatalog.All.Count} interiores) · casitas {_blips.Count} · IPL {_ipls.Loaded} · cola {_loot.Pending}";

        /// <summary>Dentro de un sitio que no vale de refugio (hospital, tienda, comisaría…).</summary>
        public bool InsideNotRefuge
        {
            get
            {
                var site = Current;
                return On && site != null && !(site.Interior != null ? site.Interior.CanBeRefuge
                    : site.Place == LootPlace.Home || site.Place == LootPlace.Garage || site.Place == LootPlace.Workshop || site.Place == LootPlace.Office);
            }
        }

        private EnterableSite _adhoc;

        private EnterableSite Current => _state.Current == null ? null
            : _catalog.Find(_state.Current) ?? (_adhoc?.Id == _state.Current ? _adhoc : null);

        /// <summary>Tipo de botín del sitio en el que se está (manda sobre el del interior prestado).</summary>
        public LootPlace? CurrentPlace => Current?.Place;

        public void Restore(Dictionary<string, string> data)
        {
            _state.Restore(data);
            _ipls.Release();
            _anchor = Vector3.Zero;
            _outSince = 0;
            var site = Current;
            var def = site == null ? null : site.Destination ?? site.Interior;
            if (def != null) _ipls.Require(def);
            _borrowed = def != null && EnterableTransit.Borrowed(def, site.Door);
        }

        public IEnumerable<string> SaveLines => _state.Lines();

        /// <summary>Id del sitio con TP en el que se está, o nulo (también si se entra por una puerta directa).</summary>
        public string CurrentId => _state.Current;

        public bool InRefuge => _state.Current != null && _state.Current == _state.Refuge;

        /// <summary>Con el botín de interiores activo, el sistema antiguo ya no suelta objetos (solo infectados).</summary>
        private static bool InteriorLootOn => Diagnostics.Switches.On(InteriorLootSettings.Switch);

        /// <summary>Se llama al fijar el refugio: si el jugador está dentro de un sitio, ese sitio pasa a ser su refugio.</summary>
        public void ClaimIfInside()
        {
            if (_state.Current != null) _state.Refuge = _state.Current;
        }

        public void Update(Ped player)
        {
            if (!On) return;
            if (_state.Current != null)
            {
                bool inside = Indoors.Is(player);
                if (inside && _anchor == Vector3.Zero) _anchor = player.Position;
                if (inside || player.IsDead || !GTA.UI.Screen.IsFadedIn) _outSince = 0;
                else if (_outSince == 0) _outSince = Game.GameTime;
                else if (Game.GameTime - _outSince > 1000) { Outside(player); return; }
                _ipls.Update(player.Position, _catalog, _state.Current);
                _loot.Pump(EnterableSettings.LootPerStep);
                return;
            }
            var at = player.Position;
            if (Switches.On(EnterableSettings.SwitchHouses)) _scanner.Update(at, _catalog);
            _blips.Update(at, _catalog, _state);
            _ipls.Update(at, _catalog, null);
            _loot.Pump(EnterableSettings.LootPerStep);
            _doors.Update(at, _catalog.All);
            _close = _catalog.All.Where(s => !s.Direct && s.Door.DistanceTo2D(at) < EnterableSettings.MarkerRadius + 10f).ToList();
            foreach (var site in _close.Where(s => s.DoorNeedsGround || float.IsNaN(s.Door.Z)))
                if (Spawn.Ground(new Vector3(site.Door.X, site.Door.Y, at.Z), out var ground)) { site.Door = ground; site.DoorNeedsGround = false; }
            StockDirect(at);
        }

        /// <summary>
        /// Los sitios que se entran andando no tienen TP, pero su botín sale igual: al acercarse (con el interior ya cargado) se
        /// busca el espacio tras la puerta, el mismo que usaba el TP, y se reparte ahí. Se apunta como saqueado con el mismo reabastecimiento.
        /// </summary>
        private void StockDirect(Vector3 at)
        {
            if (Game.GameTime < _nextDirect) return;
            _nextDirect = Game.GameTime + 1500;
            foreach (var site in _catalog.All)
            {
                if (!site.Direct || float.IsNaN(site.Door.Z) || site.Id == _state.Refuge || _state.Looted(site.Id)) continue;
                if (site.Door.DistanceTo2D(at) > 25f || Math.Abs(site.Door.Z - at.Z) > 6f) continue;
                if (!EnterableTransit.Probe(site.Door, out var inside)) continue;
                if (_loot.Stock(site, inside, !InteriorLootOn))
                {
                    _state.MarkLooted(site.Id, EnterableSettings.RefillMs);
                    Diagnostics.StuckLog.Trace($"[sitios] botin directo {site.Id} en ({inside.X:0},{inside.Y:0},{inside.Z:0})");
                }
                return;
            }
        }

        /// <summary>Cada fotograma: la flecha sobre las puertas cercanas.</summary>
        public void Draw(Ped player)
        {
            if (!On) return;
            if (_state.Current != null) { DrawEmergency(player); return; }
            foreach (var site in _close)
                if (!float.IsNaN(site.Door.Z) && site.Door.DistanceTo(player.Position) < EnterableSettings.MarkerRadius)
                    EnterableMarker.Draw(site.Door);
        }

        public (string Text, Vector3 At)? Prompt(Ped player)
        {
            if (!On || player.IsInVehicle()) return null;
            if (_state.Current != null)
                return CanLeave(player) ? ("Pulsa ~INPUT_CONTEXT~ para salir", _anchor + new Vector3(0f, 0f, 1.1f)) : ((string, Vector3)?)null;
            var site = NearDoor(player);
            if (site == null) return null;
            string who = site.Id == _state.Refuge ? "tu refugio" : site.Name;
            return ($"Pulsa ~INPUT_CONTEXT~ para entrar en {who}", site.Door + new Vector3(0f, 0f, 1.1f));
        }

        public bool Use(Ped player)
        {
            if (!On || player.IsInVehicle()) return false;
            if (_state.Current != null)
            {
                string block = LeaveBlock(player);
                if (block != null) { Trace(player, "bloqueado: " + block); return false; }
                Leave(player);
                return true;
            }
            var site = NearDoor(player);
            if (site == null) return false;
            if (_state.Unavailable.Contains(site.Id))
            {
                UltimoRefugio.Ui.Notices.Fail("No se puede entrar: el sitio no está disponible.");
                return true;
            }
            Go(player, site);
            return true;
        }

        /// <summary>Entrada de reserva para otro sistema cuyo interior ha fallado: un sitio sin puerta propia en el catálogo.</summary>
        public void EnterBorrowed(Ped player, string name, LootPlace place, int infected)
        {
            if (!On || _state.Current != null) return;
            var at = player.Position;
            _adhoc = new EnterableSite { Id = $"e{(int)at.X}_{(int)at.Y}", Name = name, Place = place, Door = at, Quality = 0.4f, Infected = infected };
            if (!_state.Unavailable.Contains(_adhoc.Id)) Go(player, _adhoc);
        }

        private void Go(Ped player, EnterableSite site)
        {
            bool entered = _transit.Enter(player, site, _state);
            Diagnostics.StuckLog.Trace($"[sitios] entrar {site.Id} puerta=({site.Door.X:0},{site.Door.Y:0},{site.Door.Z:0}) interior={(site.Interior == null ? "-" : site.Interior.Id)} -> {(entered ? "dentro" : "no disponible")}");
            if (!entered) return;
            _state.Current = site.Id;
            _anchor = player.Position;
            _borrowed = _transit.LastBorrowed;
            _outSince = 0;
            _lockUntil = Game.GameTime + EnterableSettings.ExitLockMs;
            // El sitio se apunta como saqueado antes de soltar nada: si no hay sitio para objetos se reintenta otro día.
            if (site.Id != _state.Refuge && !_state.Looted(site.Id) && _loot.Stock(site, _anchor, !InteriorLootOn)) _state.MarkLooted(site.Id, EnterableSettings.RefillMs);
            _moved();
        }

        // De un interior solo se sale con el botón: al prestado se devuelve; si no, el sitio se da por cerrado sin mover al jugador.
        private void Outside(Ped player)
        {
            _outSince = 0;
            if (_borrowed && _anchor != Vector3.Zero && _anchor.DistanceTo(player.Position) < 150f)
            {
                InteriorCheck.Land(player, _anchor, EnterableSettings.LoadMs);
                return;
            }
            _state.Current = null;
            _anchor = Vector3.Zero;
            _loot.Cancel();
            _transit.Unpin();
            _emergency.Reset();
            StuckLog.Trace("[sitios] cerrado: ya no está dentro");
        }

        public void Clear()
        {
            _blips.Clear();
            _loot.Cancel();
            _transit.Unpin();
            if (_state.Current == null) _ipls.Clear();
        }

        private bool CanLeave(Ped player) => LeaveBlock(player) == null;

        private string LeaveBlock(Ped player)
        {
            if (Game.GameTime < _lockUntil) return "recién entrado";
            if (_anchor == Vector3.Zero) return "sin ancla";
            return _anchor.DistanceTo(player.Position) < EnterableSettings.ExitReach ? null : "lejos del ancla";
        }

        /// <summary>Salida de emergencia (menú del mod): siempre disponible mientras se esté dentro de un sitio.</summary>
        public bool ForceExit(Ped player)
        {
            if (!On || _state.Current == null) return false;
            Leave(player);
            return true;
        }

        // Mantener actuar lejos del ancla saca al jugador aunque el ancla sea incorrecta.
        private void DrawEmergency(Ped player)
        {
            if (Ui.UiModal.Active || player.IsInVehicle() || CanLeave(player)
                || !Ui.InteractionArbiter.Claim("salir_emergencia", Ui.InteractionArbiter.Rest, 0f)) { _emergency.Reset(); return; }
            Ui.WorldPrompt.Show($"Mantén {Ui.InputGlyphs.Interact} para salir", player.Position + new Vector3(0f, 0f, 1.3f), _emergency.Progress, Controls.Name(Controls.Interact));
            if (_emergency.Read()) { Trace(player, "emergencia (mantener)"); Leave(player); }
        }

        private void Leave(Ped player)
        {
            var site = Current;
            bool ok = _transit.Exit(player, _state, _moved, site == null ? Vector3.Zero : site.Door);
            Trace(player, ok ? "ok" : "bloqueado: sin destino");
            if (!ok) return;
            _loot.Cancel();
            _state.Current = null;
            _anchor = Vector3.Zero;
            _emergency.Reset();
        }

        private void Trace(Ped player, string result)
        {
            var p = player.Position;
            Diagnostics.StuckLog.Trace($"[sitios] salir id={_state.Current} desde=({p.X:0},{p.Y:0},{p.Z:0}) ancla=({_anchor.X:0},{_anchor.Y:0},{_anchor.Z:0}) {result}");
        }

        private EnterableSite NearDoor(Ped player)
        {
            var p = player.Position;
            return _close.FirstOrDefault(s => !float.IsNaN(s.Door.Z) && s.Door.DistanceTo2D(p) < EnterableSettings.DoorReach
                && Math.Abs(s.Door.Z - p.Z) < 2.5f);
        }
    }
}
