using GTA;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Aplica al vehículo personal vivo su blindaje y su tinte (al cargarlo, al cambiar de nivel) y vigila el daño parcial.</summary>
    internal sealed class VehicleUpgradeService
    {
        private readonly PersonalCar _personal;
        private readonly VehicleUpgrades _upgrades;
        private readonly ArmorGuard _guard;
        private Vehicle _applied;
        private int _handle = -1, _armor = -1, _tint = -1;

        public VehicleUpgradeService(PersonalCar personal, VehicleUpgrades upgrades, VehicleDamage damage)
        {
            _personal = personal;
            _upgrades = upgrades;
            _guard = new ArmorGuard(damage);
        }

        public int Armor => _upgrades.Armor(_personal.Id);
        public int Tint => _upgrades.Tint(_personal.Id);

        /// <summary>Blindaje de este vehículo si es el personal; 0 si no.</summary>
        public int ArmorOf(Vehicle vehicle) => IsMine(vehicle) ? Armor : 0;

        /// <summary>Nivel de tinte (0-3) si es el personal; 0 si no.</summary>
        public int TintOf(Vehicle vehicle) => IsMine(vehicle) ? Tint : 0;

        public void SetArmor(int level)
        {
            if (_personal.Id != null) _upgrades.SetArmor(_personal.Id, level);
        }

        public void SetTint(int level)
        {
            if (_personal.Id != null) _upgrades.SetTint(_personal.Id, level);
        }

        public void Update()
        {
            var car = _personal.Live;
            // El que deja de ser tuyo pierde la protección (las mejoras siguen guardadas con él).
            if (_applied != null && _applied.Exists() && !_personal.IsMine(_applied))
            {
                ArmorEffect.Apply(_applied, 0);
                _handle = -1;
                _applied = null;
            }
            if (car != null) _applied = car;
            if (car == null) { _handle = -1; _guard.Update(null, 0); return; }
            int armor = Armor, tint = Tint;
            if (car.Handle != _handle || armor != _armor || tint != _tint)
            {
                bool first = car.Handle != _handle;
                int prevArmor = first ? 0 : _armor, prevTint = first ? 0 : _tint;
                if (armor != prevArmor)
                {
                    ArmorEffect.Apply(car, armor);
                    ArmorVisuals.Apply(car, armor);
                }
                if (tint != prevTint) Function.Call(Hash.SET_VEHICLE_WINDOW_TINT, car, VehicleUpgradeSettings.TintNative[tint]);
                _handle = car.Handle;
                _armor = armor;
                _tint = tint;
            }
            _guard.Update(car, armor);
        }

        private bool IsMine(Vehicle vehicle)
        {
            var car = _personal.Live;
            return vehicle != null && car != null && vehicle.Handle == car.Handle;
        }
    }
}
