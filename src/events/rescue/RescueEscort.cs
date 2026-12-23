using GTA;
using GTA.Native;

namespace UltimoRefugio.Events.Rescue
{
    /// <summary>Que el socorrido siga al jugador a pie y suba y baje de su vehículo.</summary>
    internal sealed class RescueEscort
    {
        private const int OrderMs = 4000;
        private const float BoardReach = 30f, BoardSpeed = 3f;
        private int _nextOrder;
        private bool _wasRiding, _toldFull;

        public void Reset()
        {
            _nextOrder = 0;
            _wasRiding = false;
            _toldFull = false;
        }

        public void Update(Ped player, Ped ped)
        {
            var ride = player.CurrentVehicle;
            // Al subir o bajar del vehículo se ordena al momento.
            if (_wasRiding != (ride != null)) { _wasRiding = ride != null; _nextOrder = 0; _toldFull = false; }
            if (ride != null && ped.CurrentVehicle == ride) return;
            if (Game.GameTime < _nextOrder) return;
            _nextOrder = Game.GameTime + OrderMs;
            if (ped.IsInVehicle()) { ped.Task.LeaveVehicle(); return; }
            if (ride != null && ride.Speed < BoardSpeed && ride.Position.DistanceTo(ped.Position) < BoardReach)
            {
                if (FreeSeat(ride) is int seat)
                {
                    // Subir tarda más que el resto de órdenes: no se interrumpe.
                    _nextOrder = Game.GameTime + OrderMs * 2;
                    ped.Task.EnterVehicle(ride, (VehicleSeat)seat);
                    return;
                }
                if (!_toldFull) UltimoRefugio.Ui.Notices.Warn("No hay asiento libre para el superviviente.");
                _toldFull = true;
            }
            if (ped.Position.DistanceTo(player.Position) > 3f)
                Function.Call(Hash.TASK_FOLLOW_TO_OFFSET_OF_ENTITY, ped, player, 0f, -2f, 0f, 3f, -1, 2f, true);
        }

        private static int? FreeSeat(Vehicle ride)
        {
            int seats = Function.Call<int>(Hash.GET_VEHICLE_MAX_NUMBER_OF_PASSENGERS, ride);
            for (int i = 0; i < seats; i++)
                if (Function.Call<bool>(Hash.IS_VEHICLE_SEAT_FREE, ride, i, false)) return i;
            return null;
        }
    }
}
