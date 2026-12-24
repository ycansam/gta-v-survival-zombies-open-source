using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;
using UltimoRefugio.Vehicles;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>Crea, mueve y retira personajes, vehículos y objetos de la campaña (estado deseado).</summary>
    internal sealed class CastDirector
    {
        private const float SpawnAt = 220f, DropAt = 380f, VehicleSpawnAt = 120f;
        private const int ReorderMs = 2500;

        private readonly Dictionary<string, CastEntry> _cast = new Dictionary<string, CastEntry>();
        private readonly CastSpawner _spawner;
        private readonly Fuel _fuel;
        private readonly MissionFleet _fleet;
        private readonly Convoys.RoadGraph _roads;
        private int _nextReorder;
        // Vehículo al que subir al jugador en cuanto exista.
        private string _mount;

        public CastDirector(CastSpawner spawner, Fuel fuel, Convoys.RoadGraph roads, MissionFleet fleet)
        {
            _fleet = fleet;
            _roads = roads;
            _spawner = spawner;
            _fuel = fuel;
        }

        public bool Has(string id) => _cast.ContainsKey(id);

        public CastEntry Find(string id) => _cast.TryGetValue(id, out var entry) ? entry : null;

        public void Actor(string id, Role role, Spot at, Act act)
        {
            var position = Vec(at);
            // El mismo papel en otro sitio lejano es otra escena: se rehace allí.
            if (_cast.TryGetValue(id, out var old))
            {
                if (old.Where.DistanceTo(position) > 25f || old.Ride != null) Remove(id);
                else { Order(id, act, null); return; }
            }
            _cast[id] = new CastEntry { Id = id, Role = role, Act = act, Position = position, Heading = at.Heading, Dirty = true };
        }

        public void Order(string id, Act act, Spot? to)
        {
            var entry = Find(id);
            if (entry == null) return;
            entry.Act = act;
            entry.Target = to.HasValue ? Vec(to.Value) : (Vector3?)null;
            entry.Dirty = true;
        }

        public void Vehicle(string id, string model, Spot at)
        {
            if (_cast.TryGetValue(id, out var old))
            {
                // El vehículo que ya usas se respeta.
                if (old.Where.DistanceTo(Vec(at)) < 60f || Game.Player.Character.CurrentVehicle == old.Entity && old.Exists) return;
                Remove(id);
            }
            _cast[id] = new CastEntry { Id = id, Model = model, Position = Vec(at), Home = Vec(at), Heading = at.Heading };
        }

        public void Bring(string id, Spot at)
        {
            if (Find(id) is CastEntry entry) _fleet.Bring(entry, Vec(at), at.Heading);
        }

        public void ForgetVehicles() => _fleet.Forget();

        public void Prop(string id, string model, Spot at)
        {
            Remove(id);
            _cast[id] = new CastEntry { Id = id, Model = model, Position = Vec(at), Heading = at.Heading, Seat = int.MinValue };
        }

        public void Seat(string actor, string vehicle, int seat)
        {
            var entry = Find(actor);
            if (entry == null) return;
            entry.Ride = vehicle;
            entry.Seat = seat;
            entry.Dirty = true;
        }

        public void Drive(string vehicle, Spot to, float speed)
        {
            var entry = Find(vehicle);
            if (entry == null) return;
            var target = Vec(to);
            if (entry.DriveTo == target && entry.Speed == speed) return;
            if (entry.DriveTo != target) entry.Chauffeur = null;
            entry.DriveTo = target;
            entry.Speed = speed;
        }

        /// <summary>Vehículo del reparto que crea la campaña (los que se conservan van por los coches recordados).</summary>
        public bool Owns(Vehicle vehicle) => _cast.Values.Any(e => !e.IsActor && e.Entity == vehicle && MissionRides.Of(e.Id) == null);

        public bool DrivenByCast(string vehicle) => _cast.Values.Any(e => e.Ride == vehicle && e.Seat == -1);

        public void Remove(string id)
        {
            if (!_cast.TryGetValue(id, out var entry)) return;
            if (entry.Exists && entry.Entity is Ped gone)
            {
                Diagnostics.Removals.Log("reparto-campaña", gone);
                CastIdentity.Remove(gone);
            }
            if (!entry.IsActor && entry.Seat != int.MinValue) _fleet.Drop(entry);
            else if (entry.Exists && entry.Entity != Game.Player.Character.CurrentVehicle) entry.Entity.Delete();
            else if (entry.Exists) entry.Entity.MarkAsNoLongerNeeded();
            _cast.Remove(id);
        }

        public void Clear()
        {
            foreach (var id in _cast.Keys.ToList()) Remove(id);
            _mount = null;
        }

        public void Capture(ResumeMark mark)
        {
            var current = Game.Player.Character.CurrentVehicle;
            foreach (var entry in _cast.Values.Where(e => !e.IsActor && e.Seat != int.MinValue))
            {
                var at = entry.Where;
                float heading = entry.Exists ? entry.Entity.Heading : entry.Heading;
                mark.Vehicles.Add(new VehicleMark { Id = entry.Id, Model = entry.Model, At = new Spot(at.X, at.Y, at.Z, heading) });
                if (entry.Exists && current == entry.Entity) mark.Riding = entry.Id;
            }
        }

        public void Park(string id, Spot at)
        {
            var entry = Find(id);
            if (entry == null || entry.Exists) return;
            entry.Position = Vec(at);
            entry.Heading = at.Heading;
        }

        public void Mount(string vehicle) => _mount = vehicle;

        // Al volante si nadie del reparto conduce; si no, en un asiento que nadie tenga asignado.
        private void Board(CastEntry entry, Ped player)
        {
            _mount = null;
            var car = (Vehicle)entry.Entity;
            for (int seat = -1; seat < car.PassengerCapacity; seat++)
                if (!_cast.Values.Any(e => e.Ride == entry.Id && e.Seat == seat) && Function.Call<bool>(Hash.IS_VEHICLE_SEAT_FREE, car, seat, false))
                {
                    Function.Call(Hash.SET_PED_INTO_VEHICLE, player, car, seat);
                    return;
                }
        }

        /// <summary>Cada fotograma.</summary>
        public void Update(Ped player)
        {
            bool reorder = Game.GameTime >= _nextReorder;
            if (reorder) _nextReorder = Game.GameTime + ReorderMs;
            // Los vehículos primero: los pasajeros los necesitan.
            foreach (var entry in _cast.Values.OrderBy(e => e.IsActor ? 1 : 0).ToList())
            {
                bool vehicle = !entry.IsActor && entry.Seat != int.MinValue;
                if (vehicle)
                {
                    if (!entry.Exists || entry.Entity.IsDead && MissionRides.Of(entry.Id) != null)
                    {
                        bool found = _fleet.Find(entry);
                        _fleet.Show(entry, player);
                        if (!found && Game.GameTime >= entry.NextTry && entry.Where.DistanceTo(player.Position) < VehicleSpawnAt)
                        {
                            _spawner.Create(entry);
                            if (entry.Exists) _fleet.Created(entry);
                        }
                        if (!entry.Exists) continue;
                    }
                    else _fleet.Show(entry, player);
                }
                if (!entry.Exists)
                {
                    // Quien te sigue aparece a tu espalda, esté donde estuviera.
                    if (entry.Act == Act.Follow && entry.Position.DistanceTo(player.Position) > SpawnAt)
                        entry.Position = player.Position - player.ForwardVector * 4f;
                    if (Game.GameTime >= entry.NextTry && entry.Where.DistanceTo(player.Position) < SpawnAt) _spawner.Create(entry);
                    continue;
                }
                if (entry.Id == _mount) Board(entry, player);
                if (entry.IsActor) Tend(entry, player, reorder);
                else if (entry.DriveTo.HasValue)
                {
                    // El depósito del mod viene a medias: sin esto el viaje se queda parado.
                    if (reorder) { _fuel.Set((Vehicle)entry.Entity, 100f); MissionVehicle.Heal((Vehicle)entry.Entity); }
                    Steer(entry);
                }
                if (entry.Entity.Position.DistanceTo(player.Position) > DropAt && entry.Act != Act.Follow && entry.Ride == null
                    && !entry.DriveTo.HasValue)
                {
                    entry.Position = entry.Entity.Position;
                    if (entry.Entity is Ped far)
                    {
                        Diagnostics.Removals.Log("reparto-campaña", far);
                        CastIdentity.Remove(far);
                    }
                    entry.Entity.Delete();
                    entry.Entity = null;
                    entry.Dirty = true;
                }
            }
        }

        private void Tend(CastEntry entry, Ped player, bool reorder)
        {
            var ped = (Ped)entry.Entity;
            if (entry.Ride != null && Find(entry.Ride) is CastEntry ride)
            {
                if (ride.Exists && ped.CurrentVehicle != ride.Entity)
                {
                    Function.Call(Hash.SET_PED_INTO_VEHICLE, ped, ride.Entity, entry.Seat);
                    if (entry.Seat == -1) ride.DriveDirty = true;
                }
                return;
            }
            if (entry.Act == Act.Follow && Accompany(ped, player, reorder)) return;
            if (entry.Dirty)
            {
                entry.Dirty = false;
                ActorMoves.Apply(ped, entry.Act, entry.Target, entry.Role == Campaign.Role.Dog);
            }
        }

        // Sube y baja con el jugador y no se queda atrás. Verdadero si ya está atendido.
        private static bool Accompany(Ped ped, Ped player, bool reorder)
        {
            var car = player.CurrentVehicle;
            if (car != null)
            {
                if (reorder && ped.CurrentVehicle != car && car.PassengerCapacity > 0)
                    for (int seat = 0; seat < car.PassengerCapacity; seat++)
                        if (Function.Call<bool>(Hash.IS_VEHICLE_SEAT_FREE, car, seat, false))
                        {
                            Function.Call(Hash.SET_PED_INTO_VEHICLE, ped, car, seat);
                            break;
                        }
                return true;
            }
            if (ped.IsInVehicle()) { if (reorder) Function.Call(Hash.TASK_LEAVE_VEHICLE, ped, ped.CurrentVehicle, 0); return true; }
            if (reorder && ped.Position.DistanceTo(player.Position) > 45f)
                ped.Position = Snap(player.Position - player.ForwardVector * 4f);
            if (reorder && ped.Position.DistanceTo(player.Position) > 3.5f) ActorMoves.Follow(ped);
            return false;
        }

        private void Steer(CastEntry entry)
        {
            var vehicle = (Vehicle)entry.Entity;
            var driver = vehicle.Driver;
            if (driver == null || driver == Game.Player.Character) return;
            if (entry.Chauffeur == null) entry.Chauffeur = new RouteDriver(_roads, entry.DriveTo.Value);
            if (entry.DriveDirty) entry.Chauffeur.Reissue("vehículo o conductor repuesto");
            entry.DriveDirty = false;
            entry.Chauffeur.Update(driver, vehicle, entry.Speed);
        }

        public static Vector3 Vec(Spot at) => new Vector3(at.X, at.Y, at.Z);

        /// <summary>Al suelo si está cargado; en interiores se respeta la altura dada.</summary>
        public static Vector3 Snap(Vector3 at)
        {
            if (Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, at.X, at.Y, at.Z + 0.5f) != 0) return at;
            float height = World.GetGroundHeight(at + new Vector3(0f, 0f, 2.5f));
            if (height == 0f) height = World.GetGroundHeight(at + new Vector3(0f, 0f, 40f));
            return height == 0f ? at : new Vector3(at.X, at.Y, height);
        }
    }
}
