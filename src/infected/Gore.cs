using GTA;
using GTA.Math;

namespace UltimoRefugio.Infected
{
    /// <summary>Todo el gore de un atropello: sangre en el suelo y en el coche, con su registro.</summary>
    internal sealed class Gore
    {
        private readonly BloodStains _ground = new BloodStains();
        private readonly BloodOnCar _car = new BloodOnCar();

        public void Run(Ped victim, Vehicle vehicle, Vector3 way, float speed)
        {
            int spots = _ground.Splash(victim.Position, way, speed);
            _car.Add(vehicle, speed);
            Diagnostics.StuckLog.Add(victim.Position, $"gore: atropello a {speed:0.0} m/s, {spots} manchas (total {_ground.Total})");
        }

        public void Update()
        {
            _ground.Update();
            _car.Update();
        }
    }
}
