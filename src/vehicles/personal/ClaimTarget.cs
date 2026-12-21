using GTA;
using GTA.Math;

namespace UltimoRefugio.Vehicles
{
    /// <summary>Busca el vehículo (de cualquier tipo) que el jugador a pie tiene a menos de 3 m de su carrocería y aún no es suyo.</summary>
    internal sealed class ClaimTarget
    {
        public const float Reach = 3f;
        private const float SearchRadius = 14f;
        private const int ScanMs = 200;

        private readonly System.Func<string> _personalId;
        private readonly Memory.ParkedCars _parked;
        private readonly System.Func<bool> _hasCar;
        private Vehicle _found;
        private int _next;

        public ClaimTarget(Memory.ParkedCars parked, System.Func<string> personalId, System.Func<bool> hasCar = null)
        {
            _hasCar = hasCar;
            _parked = parked;
            _personalId = personalId;
        }

        public Vehicle Find(Ped player)
        {
            if (player.IsInVehicle() || player.IsDead || _hasCar != null && _hasCar()) return _found = null;
            if (Game.GameTime >= _next)
            {
                _next = Game.GameTime + ScanMs;
                _found = Search(player);
            }
            return _found != null && _found.Exists() ? _found : null;
        }

        private Vehicle Search(Ped player)
        {
            Vehicle best = null;
            float bestDistance = Reach;
            string mine = _personalId();
            foreach (var vehicle in World.GetNearbyVehicles(player.Position, SearchRadius))
            {
                if (vehicle == null || !vehicle.Exists() || vehicle.Driver != null && vehicle.Driver.Exists()) continue;
                if (mine != null && _parked.IdOf(vehicle) == mine) continue;
                float distance = DistanceToBody(vehicle, player.Position);
                if (distance < bestDistance) { bestDistance = distance; best = vehicle; }
            }
            return best;
        }

        // Distancia horizontal del punto a la caja del modelo (no al centro: un camión mide 12 m).
        private static float DistanceToBody(Vehicle vehicle, Vector3 point)
        {
            var (min, max) = vehicle.Model.Dimensions;
            var local = vehicle.GetPositionOffset(point);
            float dx = System.Math.Max(System.Math.Max(min.X - local.X, local.X - max.X), 0f);
            float dy = System.Math.Max(System.Math.Max(min.Y - local.Y, local.Y - max.Y), 0f);
            return (float)System.Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
