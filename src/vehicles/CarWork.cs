using GTA;
using GTA.Math;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Memory;
using UltimoRefugio.Search;
using UltimoRefugio.Resources;

namespace UltimoRefugio.Vehicles
{
    /// <summary>
    /// Fachada del trabajo a pie con los vehículos ajenos: mira junto a qué parte está el jugador y, según sea, abre el
    /// maletero o el interior, o repara el motor. Lleva también el panel del motor y la reparación en curso.
    /// </summary>
    internal sealed class CarWork
    {
        private const float ScanRadius = 6f, DropRadius = 7f;
        private const int ScanMs = 250;

        private readonly VehicleStorage _storage;
        private readonly VehicleZones _zones = new VehicleZones();
        private readonly EngineRepair _repair;
        private readonly RepairPanel _panel;
        private readonly ParkedCars _parked;
        private readonly Inventory _inventory;
        private readonly CarModsMenu _mods;
        private readonly System.Func<string> _personalId;
        private readonly System.Func<Vehicle, int> _armorOf;
        private Vehicle _target;
        private VehicleZone _zone;
        private Vector3 _anchor;
        private RepairNeeds _needs;
        private int _nextScan;

        public CarWork(Inventory inventory, ParkedCars parked, VehicleDamage damage, VehicleStorage storage,
            CarModsMenu mods, System.Func<string> personalId, System.Func<Vehicle, int> armorOf)
        {
            _storage = storage;
            _inventory = inventory;
            _parked = parked;
            _mods = mods;
            _personalId = personalId;
            _armorOf = armorOf;
            _repair = new EngineRepair(inventory, damage, parked);
            _panel = new RepairPanel(inventory);
        }

        /// <summary>El aviso flotante de lo que se puede hacer ahora y dónde ponerlo; texto nulo si nada.</summary>
        public (string Text, Vector3 At) Prompt(Ped player)
        {
            if (_repair.Working || _target == null) return (null, Vector3.Zero);
            bool bike = _target.Model.IsBike || _target.Model.IsBicycle;
            switch (_zone)
            {
                case VehicleZone.Trunk: return (bike ? "Pulsa ~INPUT_CONTEXT~ para abrir las alforjas" : "Pulsa ~INPUT_CONTEXT~ para abrir el maletero", _anchor);
                case VehicleZone.Cabin: return ("Pulsa ~INPUT_CONTEXT~ para registrar los asientos", _anchor);
                case VehicleZone.Glovebox: return ("Pulsa ~INPUT_CONTEXT~ para registrar la guantera", _anchor);
                case VehicleZone.RearSeats: return ("Pulsa ~INPUT_CONTEXT~ para registrar los asientos traseros", _anchor);
                case VehicleZone.Engine:
                    return IsMine(_target) && _needs != null && _needs.Level == RepairLevel.None && !_mods.Busy
                        ? ("Pulsa ~INPUT_CONTEXT~ para mejorar tu vehículo (blindaje y cristales)", _anchor) : (null, Vector3.Zero);
                default: return (null, Vector3.Zero);
            }
        }

        private bool IsMine(Vehicle vehicle) => vehicle != null && _personalId() != null && _parked.IdOf(vehicle) == _personalId();

        public Actions.ILongAction Repair => _repair;

        /// <summary>Acción con la tecla de actuar. Falso si aquí no hay nada que hacer con un vehículo.</summary>
        public bool Use(Ped player, StorageMenu menu, SearchSession search)
        {
            if (_repair.Working)
            {
                _repair.Cancel(player, "Reparación cancelada.");
                return true;
            }
            if (_target == null || !_target.Exists() || player.IsInVehicle()) return false;
            var vehicle = _target;
            switch (_zone)
            {
                case VehicleZone.Trunk:
                case VehicleZone.Cabin:
                case VehicleZone.Glovebox:
                case VehicleZone.RearSeats:
                    var zone = _zone;
                    if (zone != VehicleZone.Trunk && !VehicleClassSpace.HasCabin(vehicle.ClassType)) return false;
                    return Look(player, vehicle, zone, menu, search);
                case VehicleZone.Engine:
                    if (_needs != null && _needs.Level == RepairLevel.None && IsMine(vehicle))
                    {
                        _mods.Open(vehicle, false);
                        return true;
                    }
                    if (_needs == null || _needs.Level == RepairLevel.None) return false;
                    if (!_repair.CanPay(_needs))
                    {
                        // Con herramientas, de un motor averiado que no se puede arreglar se sacan piezas.
                        if (!IsMine(vehicle) && _inventory.Slots.Count("tools") > 0) return Look(player, vehicle, VehicleZone.Engine, menu, search);
                        UltimoRefugio.Ui.Notices.Fail("Faltan piezas: míralas en el panel del motor.");
                        return true;
                    }
                    _repair.Begin(player, vehicle, _anchor, _zones.EngineSign(vehicle), _needs);
                    return true;
                default:
                    return false;
            }
        }

        private bool Look(Ped player, Vehicle vehicle, VehicleZone zone, StorageMenu menu, SearchSession search)
        {
            if (_storage.Visited(vehicle, zone)) return Open(vehicle, zone, menu);
            var at = vehicle.Position;
            search.Begin(player, new SearchRequest
            {
                Title = "Registrando: " + VehicleSource.NameOf(zone).ToLowerInvariant(), At = _anchor,
                Kind = zone == VehicleZone.Trunk || zone == VehicleZone.Engine ? SearchKind.Trunk
                    : zone == VehicleZone.Glovebox ? SearchKind.Glovebox : SearchKind.Furniture,
                Valid = () => vehicle.Exists() && vehicle.Position.DistanceTo(at) < 0.5f,
                Done = () => Open(vehicle, zone, menu),
            });
            return true;
        }

        private bool Open(Vehicle vehicle, VehicleZone zone, StorageMenu menu)
        {
            var box = _storage.Get(vehicle, zone);
            if (box == null) return false;
            // Se apunta ya al abrir: un autoguardado con el menú abierto no puede guardar la mochila sin el coche.
            _storage.MarkModified(vehicle, zone);
            menu.Open(new VehicleSource(vehicle, zone), box, () => _storage.MarkModified(vehicle, zone));
            return true;
        }

        /// <summary>Cada fotograma: elige el vehículo cercano, mide la zona, lleva la reparación y dibuja el panel.</summary>
        public void UpdateEveryFrame(Ped player)
        {
            _repair.Update(player);
            if (player.IsInVehicle() || player.IsDead) { _target = null; return; }
            if (!_repair.Working && Game.GameTime >= _nextScan)
            {
                _nextScan = Game.GameTime + ScanMs;
                Scan(player);
            }
            if (_target == null || !_target.Exists() || _target.Position.DistanceTo(player.Position) > DropRadius)
            {
                _target = null;
                return;
            }
            if (!_repair.Working)
            {
                var hit = _zones.Classify(_target, player.Position);
                _zone = hit.Zone;
                _anchor = hit.Anchor;
            }
            DrawPanel(player);
        }

        private void Scan(Ped player)
        {
            var near = World.GetClosestVehicle(player.Position, ScanRadius);
            if (near == null || !near.Exists() || near.Driver != null && near.Driver.Exists()
                || !(near.Model.IsCar || near.Model.IsBike || near.Model.IsQuadBike || near.Model.IsBicycle))
            {
                _target = null;
                return;
            }
            _target = near;
            _needs = RepairNeeds.For(near.EngineHealth, near.IsDriveable, near.ClassType);
        }

        private void DrawPanel(Ped player)
        {
            bool inEngine = _zone == VehicleZone.Engine;
            if (_needs == null || !inEngine && _needs.Level == RepairLevel.None) return;
            var engine = _zones.EnginePoint(_target);
            float percent = System.Math.Max(0f, System.Math.Min(1000f, _target.EngineHealth)) / 10f;
            _panel.Draw(engine, _target.Position + new Vector3(0f, 0f, 1f), player.Position.DistanceTo(engine), _needs, percent, inEngine, _repair.CanPay(_needs),
                _repair.Working ? _repair.Progress : -1f, IsMine(_target) ? _armorOf(_target) : -1);
        }
    }
}
