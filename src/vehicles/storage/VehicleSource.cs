using GTA;
using GTA.Native;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Maletero o interior de un coche como origen del menú: abre y cierra su puerta.</summary>
    internal sealed class VehicleSource : IStorageSource
    {
        private readonly Vehicle _vehicle;
        private readonly VehicleZone _zone;

        public VehicleSource(Vehicle vehicle, VehicleZone zone)
        {
            _vehicle = vehicle;
            _zone = zone;
            var type = vehicle.ClassType;
            SideTitle = zone == VehicleZone.Trunk ? $"{VehicleClassSpace.TrunkName(type)} — {VehicleClassSpace.ClassName(type)}" : NameOf(zone);
        }

        public string Title => SideTitle;
        public string SideTitle { get; }
        private int Door => _zone == VehicleZone.Trunk ? 5 : _zone == VehicleZone.Engine ? 4
            : _zone == VehicleZone.Glovebox ? 1 : _zone == VehicleZone.RearSeats ? 2 : 0;

        public static string NameOf(VehicleZone zone) => zone == VehicleZone.Glovebox ? "Guantera"
            : zone == VehicleZone.RearSeats ? "Asientos traseros" : zone == VehicleZone.Engine ? "Piezas del motor"
            : zone == VehicleZone.Trunk ? "Maletero" : "Asientos delanteros";

        public bool Valid(Ped player) => _vehicle.Exists() && _vehicle.Position.DistanceTo(player.Position) <= 8f;
        public void Opened() => Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, _vehicle, Door, false, false);

        public void Closed()
        {
            if (_vehicle.Exists()) Function.Call(Hash.SET_VEHICLE_DOOR_SHUT, _vehicle, Door, false);
        }
    }
}
