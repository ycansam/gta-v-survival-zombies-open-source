using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events.Bandits
{
    /// <summary>
    /// Patrulla de un grupo que aún no ha visto al jugador: el líder (primer vivo) anda o conduce
    /// y los seguidores le acompañan. Si el líder cae, el siguiente vivo toma el mando.
    /// </summary>
    internal sealed class BanditPatrol
    {
        private readonly Encounter _group;
        private int _leader = -1, _leadCar = -1, _next;

        public BanditPatrol(Encounter group) => _group = group;

        public void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + BanditSettings.PatrolStepMs;
            var alive = _group.Alive.ToList();
            if (alive.Count == 0) return;
            var leader = alive[0];
            bool changed = leader.Handle != _leader;
            _leader = leader.Handle;
            if (_group.Vehicles.Count > 0) Drive(alive, leader, changed);
            else Walk(alive, leader, changed);
        }

        private void Walk(System.Collections.Generic.List<Ped> alive, Ped leader, bool changed)
        {
            if (changed || !leader.IsWalking)
            {
                var goal = Spawn.Around(leader.Position, BanditSettings.PatrolMin, BanditSettings.PatrolMax);
                Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, leader, goal.X, goal.Y, goal.Z, 1f, 20000, 3f, false, 0f);
            }
            if (!changed) return;
            int slot = 0;
            foreach (var ped in alive.Skip(1))
            {
                float side = (slot++ % 2 == 0 ? -1f : 1f) * (1.5f + slot / 2);
                Function.Call(Hash.TASK_FOLLOW_TO_OFFSET_OF_ENTITY, ped, leader, side, -BanditSettings.FollowDistance - slot / 2,
                    0f, 1.2f, -1, 3f, true);
            }
        }

        private void Drive(System.Collections.Generic.List<Ped> alive, Ped leader, bool changed)
        {
            Vehicle lead = null;
            foreach (var car in _group.Vehicles.Where(v => v.Exists() && v.IsDriveable))
            {
                var driver = car.GetPedOnSeat(VehicleSeat.Driver);
                if (driver == null || !driver.Exists() || driver.IsDead) continue;
                if (lead == null)
                {
                    lead = car;
                    if (car.Handle != _leadCar) { _leadCar = car.Handle; changed = true; }
                    if (changed || !driver.IsInVehicle())
                        Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, driver, car, BanditSettings.VehicleSpeed, 786603);
                }
                else if (changed)
                    Function.Call(Hash.TASK_VEHICLE_FOLLOW, driver, car, lead, BanditSettings.VehicleSpeed, 786603, BanditSettings.ConvoyGap);
            }
        }
    }
}
