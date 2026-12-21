using GTA;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Con blindaje parcial devuelve al vehículo la parte de la salud perdida (carrocería, motor, depósito) que el blindaje evita.</summary>
    internal sealed class ArmorGuard
    {
        private const int AfterHitMs = 250;
        private readonly VehicleDamage _damage;
        private int _handle;
        private float _engine, _body, _tank;

        public ArmorGuard(VehicleDamage damage) => _damage = damage;

        public void Update(Vehicle vehicle, int level)
        {
            if (vehicle == null || !vehicle.Exists()) { _handle = 0; return; }
            float engine = vehicle.EngineHealth, body = vehicle.BodyHealth, tank = vehicle.PetrolTankHealth;
            // Los golpes de infectados ya los reduce VehicleDamage: no se descuentan dos veces.
            bool own = Game.GameTime - _damage.LastHitAt < AfterHitMs;
            if (_handle == vehicle.Handle && level > 0 && level < 100 && !own)
            {
                if (engine < _engine) vehicle.EngineHealth = engine = engine + (_engine - engine) * level / 100f;
                if (body < _body) vehicle.BodyHealth = body = body + (_body - body) * level / 100f;
                if (tank < _tank) vehicle.PetrolTankHealth = tank = tank + (_tank - tank) * level / 100f;
            }
            _handle = vehicle.Handle;
            _engine = engine;
            _body = body;
            _tank = tank;
        }
    }
}
