using GTA;

namespace UltimoRefugio.Infected
{
    /// <summary>La correa: más allá de esta distancia no se empieza ni se sigue una persecución.</summary>
    internal static class Leash
    {
        private const float OnFoot = 90f, SlowCar = 70f, Cruising = 50f, Speeding = 28f;
        // 6 m/s son unos 22 km/h; 14, unos 50.
        private const float SlowSpeed = 6f, FastSpeed = 14f, NightStretch = 1.3f;

        public static float Reach(Ped prey, bool night)
        {
            float reach = prey.CurrentVehicle is Vehicle car
                ? car.Speed > FastSpeed ? Speeding : car.Speed > SlowSpeed ? Cruising : SlowCar
                : OnFoot;
            return night ? reach * NightStretch : reach;
        }
    }
}
