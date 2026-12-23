using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Un infectado golpeado por un vehículo con suficiente velocidad muere en el instante del impacto. Cuanto más grande y pesado el vehículo,
    /// menos velocidad hace falta (camiones, militares, industriales); las motos y bicis necesitan más.
    /// </summary>
    internal sealed class RunOver
    {
        private const float Reach = 140f, Margin = 0.45f, Ahead = 1.3f;
        private readonly Dictionary<int, (float Half, float Front)> _sizes = new Dictionary<int, (float, float)>();
        private readonly List<Vehicle> _moving = new List<Vehicle>();
        private readonly Dictionary<int, float> _before = new Dictionary<int, float>();
        private readonly Gore _gore = new Gore();
        private int _scanAt;

        /// <summary>Velocidad mínima (m/s) con la que este vehículo mata al atropellar.</summary>
        public static float Threshold(Vehicle vehicle)
        {
            switch (vehicle.ClassType)
            {
                case VehicleClass.Military: return 2f;
                case VehicleClass.Industrial:
                case VehicleClass.Commercial: return 2.5f;
                case VehicleClass.Utility:
                case VehicleClass.Emergency:
                case VehicleClass.Service:
                case VehicleClass.Vans: return 3f;
                case VehicleClass.SUVs:
                case VehicleClass.OffRoad: return 3.5f;
                case VehicleClass.Motorcycles: return 6f;
                case VehicleClass.Cycles: return 9f;
                default: return 4f;
            }
        }

        /// <summary>
        /// Cada fotograma: si un infectado cercano acaba de recibir el golpe de un vehículo (daño del juego, no zona), se mira en ese
        /// instante la velocidad con la que venía el vehículo (la del fotograma anterior, antes de frenar por el choque).
        /// </summary>
        public void Update(Ped player, IEnumerable<InfectedPed> infected)
        {
            _gore.Update();
            int now = Game.GameTime;
            if (now >= _scanAt)
            {
                _scanAt = now + 400;
                _moving.Clear();
                _moving.AddRange(World.GetNearbyVehicles(player.Position, Reach).Where(v => v.Exists() && v.Speed >= 1f));
            }
            if (_moving.Count == 0) return;
            foreach (var member in infected)
            {
                var ped = member.Ped;
                // A un criador no se le mata de un atropello: recibe solo el daño del golpe.
                if (ped == null || !ped.Exists() || ped.IsDead || member.Kind.IsBreeder) continue;
                foreach (var vehicle in _moving)
                {
                    if (!vehicle.Exists()) continue;
                    var rel = ped.Position - vehicle.Position;
                    if (rel.LengthSquared() > 64f) continue;
                    if (!Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, ped, vehicle, true)) continue;
                    Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, ped);
                    _before.TryGetValue(vehicle.Handle, out float before);
                    float speed = System.Math.Max(before, vehicle.Speed);
                    if (speed < Threshold(vehicle)) break;
                    var way = vehicle.Velocity;
                    way.Z = 0f;
                    if (way.LengthSquared() > 0.5f) way.Normalize();
                    ped.Kill();
                    _gore.Run(ped, vehicle, way, speed);
                    ped.ApplyForce(way * (speed * 0.4f) + new Vector3(0f, 0f, 2f));
                    break;
                }
            }
            // Velocidad de este fotograma: será la «de antes del golpe» en el siguiente.
            foreach (var vehicle in _moving) if (vehicle.Exists()) _before[vehicle.Handle] = vehicle.Speed;
        }

        private (float Half, float Front) Size(Vehicle vehicle)
        {
            int hash = vehicle.Model.Hash;
            if (_sizes.TryGetValue(hash, out var known)) return known;
            var low = new OutputArgument();
            var high = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, hash, low, high);
            var min = low.GetResult<Vector3>();
            var max = high.GetResult<Vector3>();
            return _sizes[hash] = ((max.X - min.X) / 2f, (max.Y - min.Y) / 2f);
        }
    }
}
