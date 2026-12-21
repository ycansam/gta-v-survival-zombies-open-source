using GTA;
using GTA.Math;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Vehicles
{
    /// <summary>
    /// Quita el coche original de Franklin (buffalo) aparcado junto a sus casas de GTA V (Vinewood Hills y Strawberry) para que
    /// no aparezca ni estorbe. Solo toca vehículos sin conductor que no son del mod (no persistentes del mod ni el del jugador).
    /// </summary>
    internal sealed class FranklinCarRemover
    {
        private const int ScanMs = 2000;
        private const float Radius = 28f;
        // Posiciones aproximadas de los garajes de Franklin.
        private static readonly Vector3[] Garages =
        {
            new Vector3(-14f, -1441f, 31f),  // Strawberry
            new Vector3(10f, 535f, 174f),    // Vinewood Hills
        };
        private static readonly int Buffalo = Game.GenerateHash("buffalo");
        private int _next;

        public void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + ScanMs;
            foreach (var garage in Garages)
            {
                if (player.Position.DistanceTo(garage) > 250f) continue;
                foreach (var vehicle in World.GetNearbyVehicles(garage, Radius))
                {
                    if (vehicle == null || !vehicle.Exists() || vehicle == player.CurrentVehicle) continue;
                    if (vehicle.Model.Hash != Buffalo || vehicle.Driver != null && vehicle.Driver.Exists()) continue;
                    // Los del mod (incluidos los del jugador) están registrados en ParkedCars y son persistentes; el original no.
                    if (vehicle.IsPersistent) continue;
                    vehicle.MarkAsNoLongerNeeded();
                    vehicle.Delete();
                }
            }
        }
    }
}
