using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.UI;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Vehicles
{
    /// <summary>
    /// El vehículo personal del jugador: uno solo, el que marca desde dentro. Se guarda por su id en ParkedCars (que ya
    /// recuerda dónde está y en qué estado) y se muestra siempre en el mapa con un único icono.
    /// </summary>
    internal sealed class PersonalCar
    {
        private const int UpdateMs = 500;
        // Si el nombre del enum no existe en esta versión de SHVDN, valen estos sprites del juego.
        private const int CarSprite = 225, BikeSprite = 226;

        private readonly ParkedCars _parked;
        private Vehicle _pending;
        private Blip _blip;
        private bool _bike;
        private int _next, _graceUntil;

        public PersonalCar(ParkedCars parked) => _parked = parked;

        /// <summary>Id del coche personal en ParkedCars; nulo si no hay.</summary>
        public string Id { get; private set; }

        public string SaveLine => "mycar=" + (Id ?? "");

        public void Load(Dictionary<string, string> data)
        {
            Id = data.TryGetValue("mycar", out var id) && !string.IsNullOrEmpty(id) ? id : null;
            _pending = null;
            // Margen para que ParkedCars cargue sus registros antes de dar el id por perdido.
            _graceUntil = Game.GameTime + 15000;
        }

        /// <summary>Hay un coche asignado que sigue existiendo (registrado o vivo y no destruido).</summary>
        public bool HasValid
        {
            get
            {
                if (_pending != null && _pending.Exists()) return true;
                if (Id == null) return false;
                if (Game.GameTime < _graceUntil) return true;
                var live = _parked.Live(Id);
                if (live != null) return !live.IsDead;
                return _parked.Record(Id) != null;
            }
        }

        // Libera el estado si el coche fue destruido o se perdió su registro.
        private void ReleaseIfLost()
        {
            if (Id == null || Game.GameTime < _graceUntil) return;
            if (HasValid) return;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("coche: liberar vehiculo personal perdido");
            UltimoRefugio.Ui.Notices.Warn("Tu vehículo se ha perdido: puedes elegir otro.");
            Id = null;
        }

        /// <summary>Si este vehículo es el personal.</summary>
        public bool IsMine(Vehicle vehicle) => vehicle != null && vehicle.Exists()
            && (_pending != null && _pending.Handle == vehicle.Handle || Id != null && _parked.IdOf(vehicle) == Id);

        /// <summary>Quita la asignación: el coche se queda donde está como un coche movido más, con sus mejoras guardadas.</summary>
        public void Release()
        {
            if (Id == null && _pending == null) return;
            UltimoRefugio.Diagnostics.StuckLog.Trace($"coche personal: quitado {Id}");
            Id = null;
            _pending = null;
            _graceUntil = 0;
            Clear();
            UltimoRefugio.Ui.Notices.Info("Este vehículo ya no es tuyo.");
        }

        /// <summary>Marca el vehículo en el que va el jugador, sustituyendo al anterior.</summary>
        public void Claim(Ped player)
        {
            var vehicle = player.CurrentVehicle;
            if (vehicle == null || !vehicle.Exists())
            {
                UltimoRefugio.Ui.Notices.Fail("Tienes que ir subido a un vehículo.");
                return;
            }
            Claim(vehicle);
        }

        /// <summary>Hace propio cualquier vehículo arreglado (también a pie y sin subirse); el anterior se suelta avisando.
        /// <paramref name="force"/> salta la comprobación (coches comprados, que se entregan sanos).</summary>
        public void Claim(Vehicle vehicle, bool force = false)
        {
            if (vehicle == null || !vehicle.Exists()) return;
            if (!force && !VehicleCondition.IsWorking(vehicle, out string reason))
            {
                UltimoRefugio.Ui.Notices.Fail("No puedes hacerlo tuyo: " + reason);
                return;
            }
            UltimoRefugio.Diagnostics.Breadcrumb.Step("coche: asignar vehiculo personal");
            // Los de escenario o sin registrar se apuntan en ParkedCars para que se recuerden y reaparezcan donde queden.
            string id = _parked.IdOf(vehicle);
            if (id == null && _parked.Adopt(vehicle)) id = _parked.IdOf(vehicle);
            // Un coche de plaza ya tiene id pero no registro: sin él se perdería al cargar.
            else _parked.Keep(vehicle);
            UltimoRefugio.Diagnostics.StuckLog.Trace($"coche personal: {Id ?? "ninguno"} -> {id ?? "pendiente"}");
            if (Id != null && Id != id) UltimoRefugio.Ui.Notices.Info("Sueltas tu vehículo anterior: ya no es tuyo.");
            if (id == null) _pending = vehicle;
            else { Id = id; _pending = null; }
            _bike = vehicle.Model.IsBike || vehicle.Model.IsBicycle;
            UltimoRefugio.Ui.Notices.Good("Este es ahora tu vehículo: aparece siempre en el mapa.");
            _next = 0;
        }

        /// <summary>Vehículo personal vivo en el mundo; nulo si no está cargado.</summary>
        public Vehicle Live => _parked.Live(Id);

        public void Update()
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + UpdateMs;
            if (_pending != null)
            {
                if (!_pending.Exists()) _pending = null;
                else if (_parked.IdOf(_pending) is string found) { Id = found; _pending = null; }
            }
            ReleaseIfLost();
            if (Id == null) { Clear(); return; }
            var live = _parked.Live(Id);
            var at = live != null ? live.Position : _parked.Record(Id)?.Position;
            if (!at.HasValue) { Clear(); return; }
            if (live != null) _bike = live.Model.IsBike || live.Model.IsBicycle;
            if (_blip == null || !_blip.Exists()) Create(at.Value);
            else
            {
                _blip.Position = at.Value;
                _blip.Sprite = (BlipSprite)(_bike ? BikeSprite : CarSprite);
            }
        }

        /// <summary>Quita el icono del mapa (no el vehículo asignado).</summary>
        public void Clear()
        {
            if (_blip != null && _blip.Exists()) _blip.Delete();
            _blip = null;
        }

        private void Create(Vector3 at)
        {
            UltimoRefugio.Diagnostics.Breadcrumb.Step("coche: crear icono del vehiculo personal");
            _blip = World.CreateBlip(at);
            _blip.Sprite = (BlipSprite)(_bike ? BikeSprite : CarSprite);
            _blip.Color = BlipColor.Blue;
            _blip.IsShortRange = false;
            _blip.Name = "Mi vehículo";
        }
    }
}
