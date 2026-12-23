using GTA;
using UltimoRefugio.Infected;

namespace UltimoRefugio.Camps
{
    /// <summary>Dormir en el vehículo: gratis, parado y sin infectados detrás.</summary>
    internal sealed class CarSpot : IRestSpot
    {
        private const string Chased = "Te persiguen: no es momento de dormir.";
        private const float Still = 1f;

        private readonly Horde _horde;
        private readonly Vehicle _car;

        public CarSpot(Horde horde, Vehicle car)
        {
            _horde = horde;
            _car = car;
        }

        /// <summary>Sentado en un vehículo parado, al volante o de pasajero.</summary>
        public static bool Parked(Ped player) => player.IsSittingInVehicle() && player.CurrentVehicle is Vehicle car
            && car.Exists() && car.Speed < Still && !car.IsInAir;

        public int Price => 0;

        public string Label => "Durmiéndote";

        public string Refusal(Ped player) => Chasers.Any(_horde.Members, player) ? Chased : null;

        public string Interruption(Ped player)
        {
            if (!Parked(player) || player.CurrentVehicle.Handle != _car.Handle) return "Te quedas sin dormir.";
            return Refusal(player);
        }
    }
}
