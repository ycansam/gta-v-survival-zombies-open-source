using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Convoys
{
    /// <summary>El vehículo militar con ametralladora que no se separa del camión.</summary>
    internal sealed class Escort
    {
        private const int Style = 44, FullAuto = unchecked((int)0xC6EE6B4C);
        private const float Strayed = 120f, Unnoticed = 150f;

        private Vehicle _car;
        private Ped _driver, _gunner;
        private int _target;

        /// <summary>Identificador del vehículo; 0 si no existe.</summary>
        public int Handle => _car != null && _car.Exists() ? _car.Handle : 0;

        public static bool Ready => Crew.Ready(ConvoySettings.Escort) & Crew.Ready(ConvoySettings.Soldier);

        public bool Spawn(Vector3 position, float heading, Vehicle truck, RelationshipGroup group)
        {
            _car = Crew.Vehicle(ConvoySettings.Escort, position, heading);
            if (_car == null) return false;
            _driver = Crew.Person(ConvoySettings.Soldier, position, group);
            _gunner = Crew.Person(ConvoySettings.Soldier, position, group);
            _driver?.SetIntoVehicle(_car, VehicleSeat.Driver);
            if (_gunner != null) Arm(_gunner);
            Follow(truck);
            return true;
        }

        public void Follow(Vehicle truck)
        {
            if (_driver == null || !_driver.Exists() || !_car.Exists()) return;
            Function.Call(Hash.TASK_VEHICLE_ESCORT, _driver, _car, truck, -1, ConvoySettings.Speed + 8f, Style, 30f, 0, 25f);
        }

        public void Update(Vehicle truck, IReadOnlyList<Ped> threats)
        {
            if (_car == null || !_car.Exists()) return;
            // Si se queda atrás y todo queda lejos del jugador, reaparece detrás.
            var player = Game.Player.Character.Position;
            if (_car.Position.DistanceTo(truck.Position) > Strayed && !_car.IsOnScreen
                && _car.Position.DistanceTo(player) > Unnoticed && truck.Position.DistanceTo(player) > Unnoticed)
            {
                _car.Position = truck.Position - truck.ForwardVector * 30f;
                _car.Heading = truck.Heading;
                _car.PlaceOnGround();
                Follow(truck);
            }
            if (_gunner == null || !_gunner.Exists() || _gunner.IsDead) return;
            var at = _car.Position;
            var prey = threats.Where(p => p.Exists() && !p.IsDead && p.Position.DistanceTo(at) < ConvoySettings.EscortRange)
                .OrderBy(p => p.Position.DistanceTo(at)).FirstOrDefault();
            if (prey == null || prey.Handle == _target) return;
            _target = prey.Handle;
            Function.Call(Hash.TASK_VEHICLE_SHOOT_AT_PED, _gunner, prey, 20f);
        }

        public void Delete()
        {
            _driver?.Delete();
            _gunner?.Delete();
            _car?.Delete();
        }

        private void Arm(Ped gunner)
        {
            // Al puesto de la ametralladora; si el vehículo no lo tiene, de copiloto.
            int seats = Function.Call<int>(Hash.GET_VEHICLE_MAX_NUMBER_OF_PASSENGERS, _car);
            var turret = Enumerable.Range(0, seats)
                .Where(i => Function.Call<bool>(Hash.IS_TURRET_SEAT, _car, i)).DefaultIfEmpty(0).First();
            gunner.Weapons.Give(WeaponHash.MicroSMG, 9999, true, true);
            gunner.SetIntoVehicle(_car, (VehicleSeat)turret);
            gunner.Accuracy = 85;
            Function.Call(Hash.SET_PED_FIRING_PATTERN, gunner, FullAuto);
        }
    }
}
