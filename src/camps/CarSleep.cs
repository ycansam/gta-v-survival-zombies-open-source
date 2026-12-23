using GTA;
using UltimoRefugio.Infected;

namespace UltimoRefugio.Camps
{
    /// <summary>La acción de actuar para dormir dentro del vehículo de noche.</summary>
    internal sealed class CarSleep
    {
        private readonly Rest _rest;
        private readonly Horde _horde;

        public CarSleep(Rest rest, Horde horde)
        {
            _rest = rest;
            _horde = horde;
        }

        public string Prompt(Ped player) => Available(player) ? "Pulsa ~INPUT_CONTEXT~ para dormir hasta las 7:00" : null;

        public void Use(Ped player)
        {
            if (Available(player)) _rest.Start(player, new CarSpot(_horde, player.CurrentVehicle));
        }

        private bool Available(Ped player) => !_rest.Busy && Rest.Offered && CarSpot.Parked(player);
    }
}
