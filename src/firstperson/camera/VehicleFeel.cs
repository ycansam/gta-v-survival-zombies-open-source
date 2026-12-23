using System;
using GTA;

namespace UltimoRefugio.FirstPerson
{
    /// <summary>Vibración del asfalto e inclinación al acelerar y frenar, según el tipo de vehículo.</summary>
    internal sealed class VehicleFeel
    {
        private float _speed, _lean;

        public float Vibration { get; private set; }

        /// <summary>Devuelve los grados de inclinación.</summary>
        public float Update(Vehicle vehicle, FirstPersonSettings settings, float seconds)
        {
            var (shake, lean) = Profile(vehicle.ClassType);
            float speed = vehicle.Speed, acceleration = seconds > 0f ? (speed - _speed) / seconds : 0f;
            _speed = speed;
            Vibration = vehicle.IsOnAllWheels ? shake * Math.Min(1f, speed / 35f) * settings.Vehicle : 0f;
            float target = Math.Max(-1.5f, Math.Min(1f, acceleration * 0.1f)) * lean * settings.Lean;
            _lean += (target - _lean) * Math.Min(1f, seconds * (6f - 4f * settings.Smoothing));
            return _lean;
        }

        public void Reset()
        {
            _speed = _lean = Vibration = 0f;
        }

        private static (float Shake, float Lean) Profile(VehicleClass kind)
        {
            switch (kind)
            {
                case VehicleClass.Motorcycles: return (0.35f, 0.6f);
                case VehicleClass.Commercial:
                case VehicleClass.Industrial: return (0.5f, 1.2f);
                case VehicleClass.Vans: return (0.35f, 1.1f);
                case VehicleClass.OffRoad: return (0.45f, 1f);
                case VehicleClass.Military: return (0.55f, 1f);
                case VehicleClass.Emergency: return (0.25f, 0.9f);
                case VehicleClass.Super:
                case VehicleClass.Sports: return (0.3f, 0.7f);
                case VehicleClass.Boats:
                case VehicleClass.Helicopters:
                case VehicleClass.Planes: return (0f, 0f);
                default: return (0.22f, 0.9f);
            }
        }
    }
}
