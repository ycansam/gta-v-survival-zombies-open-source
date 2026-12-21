using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events.Bandits
{
    /// <summary>
    /// Presión de los infectados sobre un grupo de bandidos. Si están acorralados dejan de combatir y huyen a un punto
    /// de reagrupación (a pie por la malla de navegación, o en su coche si lo tienen cerca). No toca la IA de los infectados.
    /// </summary>
    internal sealed class BanditPanic
    {
        private readonly Encounter _group;
        private readonly int _startSize;
        private Vector3 _goal, _lastCentre;
        private int _nextCheck, _startedAt, _stuckAt, _coolUntil, _retries;
        private bool _driving;

        public BanditPanic(Encounter group)
        {
            _group = group;
            _startSize = group.Crew.Count;
        }

        public bool Fleeing { get; private set; }

        /// <returns>Verdadero mientras el grupo huye (el cerebro no debe darles otras órdenes).</returns>
        public bool Update(Ped player, System.Func<List<Vector3>> infected)
        {
            if (Game.GameTime < _nextCheck) return Fleeing;
            _nextCheck = Game.GameTime + BanditSettings.CheckMs;
            var alive = _group.Alive.ToList();
            if (alive.Count == 0) return false;
            if (Fleeing) { Follow(alive); return Fleeing; }
            if (Game.GameTime < _coolUntil) return false;
            var threats = infected();
            if (threats.Count == 0) return false;
            if (!Cornered(alive, threats)) return false;
            Begin(alive, threats);
            return Fleeing;
        }

        private bool Cornered(List<Ped> alive, List<Vector3> threats)
        {
            int near = threats.Count(t => alive.Any(p => p.Position.DistanceTo(t) < BanditSettings.NearRadius));
            bool outnumbered = near > alive.Count * BanditSettings.OutnumberFactor;
            if (near >= BanditSettings.PanicCount && outnumbered) return true;
            if (_startSize >= 3 && alive.Count <= BanditSettings.FewLeft && near >= 2) return true;
            return alive.Any(p => p.Health < p.MaxHealth * BanditSettings.WoundedFraction
                && threats.Any(t => p.Position.DistanceTo(t) < BanditSettings.HurtNear)) && outnumbered;
        }

        private void Begin(List<Ped> alive, List<Vector3> threats)
        {
            var centre = Centre(alive);
            if (!PickGoal(centre, threats, out _goal)) return;
            Fleeing = true;
            _driving = false;
            _retries = 0;
            _startedAt = _stuckAt = Game.GameTime;
            _lastCentre = centre;
            StuckLog.Trace($"BANDIDOS huida: {alive.Count} vivos, infectados cerca; destino ({_goal.X:0},{_goal.Y:0}) a {centre.DistanceTo(_goal):0} m");
            Breadcrumb.Step($"bandidos huyen ({alive.Count})");
            Go(alive);
        }

        private void Go(List<Ped> alive)
        {
            var car = _group.Vehicle;
            bool useCar = car != null && car.Exists() && car.IsDriveable
                && alive.Any(p => p.Position.DistanceTo(car.Position) < BanditSettings.VehicleBoard);
            _driving = useCar;
            var boarding = new List<Ped>();
            foreach (var ped in alive)
            {
                Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, ped, true);
                ped.Task.ClearAll();
                if (useCar && !ped.IsInVehicle(car) && ped.Position.DistanceTo(car.Position) < BanditSettings.VehicleBoard)
                {
                    var seat = boarding.Count == 0 ? VehicleSeat.Driver : FreeSeat(car);
                    if (seat != VehicleSeat.None)
                    {
                        boarding.Add(ped);
                        Function.Call(Hash.TASK_ENTER_VEHICLE, ped, car, 9000, (int)seat, 2f, 1, 0);
                        continue;
                    }
                }
                if (useCar && ped.IsInVehicle(car)) continue;
                Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, ped, _goal.X, _goal.Y, _goal.Z, 3f, 30000, 3f, false, 0f);
            }
        }

        private static VehicleSeat FreeSeat(Vehicle car)
        {
            foreach (var seat in new[] { VehicleSeat.Passenger, VehicleSeat.LeftRear, VehicleSeat.RightRear })
                if (car.IsSeatFree(seat)) return seat;
            return VehicleSeat.None;
        }

        private void Follow(List<Ped> alive)
        {
            var centre = Centre(alive);
            var car = _group.Vehicle;
            if (_driving && car != null && car.Exists())
            {
                var driver = car.GetPedOnSeat(VehicleSeat.Driver);
                if (driver != null && driver.Exists() && alive.Any(p => p.Handle == driver.Handle) && car.Speed < 1f
                    && Game.GameTime - _startedAt > 2500 && driver.IsSittingInVehicle(car))
                    Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, driver, car, _goal.X, _goal.Y, _goal.Z, 26f, 1,
                        car.Model.Hash, 786603, 8f, 8f);
                if (car.Position.DistanceTo(_goal) < BanditSettings.ArriveRadius * 2f) { End(alive, "llegan en coche"); return; }
            }
            else if (centre.DistanceTo(_goal) < BanditSettings.ArriveRadius) { End(alive, "llegan a pie"); return; }
            if (Game.GameTime - _startedAt > BanditSettings.FleeMaxMs) { End(alive, "tiempo agotado"); return; }
            if (Game.GameTime - _stuckAt < BanditSettings.StuckCheckMs) return;
            if (_driving ? car != null && car.Exists() && car.Position.DistanceTo(_lastCentre) > 4f : centre.DistanceTo(_lastCentre) > 3f)
            {
                _stuckAt = Game.GameTime;
                _lastCentre = _driving && car != null && car.Exists() ? car.Position : centre;
                return;
            }
            if (_retries++ >= BanditSettings.MaxRetries) { End(alive, "atascados"); return; }
            _stuckAt = Game.GameTime;
            _lastCentre = centre;
            StuckLog.Trace($"BANDIDOS huida: reintento {_retries}");
            if (PickGoal(centre, new List<Vector3>(), out var next)) _goal = next;
            Go(alive);
        }

        private void End(List<Ped> alive, string why)
        {
            Fleeing = false;
            _driving = false;
            _coolUntil = Game.GameTime + BanditSettings.CooldownMs;
            var player = Game.Player.Character;
            foreach (var ped in alive)
            {
                Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, ped, false);
                if (ped.IsInVehicle()) { ped.Task.LeaveVehicle(); continue; }
                if (ped.Position.DistanceTo(player.Position) < 120f) ped.Task.FightAgainst(player);
                else ped.Task.GuardCurrentPosition();
            }
            StuckLog.Trace($"BANDIDOS huida termina: {why}, {alive.Count} vivos");
            Breadcrumb.Step($"bandidos fin huida ({why})");
        }

        private static Vector3 Centre(List<Ped> alive)
        {
            var sum = Vector3.Zero;
            foreach (var ped in alive) sum += ped.Position;
            return sum / alive.Count;
        }

        /// <summary>De varios puntos a 80-200 m, el más lejos de los infectados, en sentido contrario y con carretera cerca.</summary>
        private static bool PickGoal(Vector3 from, List<Vector3> threats, out Vector3 goal)
        {
            goal = Vector3.Zero;
            var away = Vector3.Zero;
            foreach (var t in threats) away += from - t;
            away = threats.Count == 0 ? Vector3.Zero : away.Normalized;
            float best = float.MinValue;
            for (int i = 0; i < BanditSettings.FleeTries; i++)
            {
                var spot = Spawn.Around(from, BanditSettings.FleeMin, BanditSettings.FleeMax);
                if (!Spawn.Road(spot, out var road, out _) || road.DistanceTo(spot) > 40f) continue;
                var safe = World.GetSafeCoordForPed(road, true, 16);
                var target = safe == Vector3.Zero ? road : safe;
                float clear = threats.Count == 0 ? 100f : System.Math.Min(100f, threats.Min(t => t.DistanceTo(target)));
                float heading = (target - from).Normalized.X * away.X + (target - from).Normalized.Y * away.Y;
                float score = clear + heading * 50f + 40f;
                if (score <= best) continue;
                best = score;
                goal = target;
            }
            return best > float.MinValue;
        }
    }
}
