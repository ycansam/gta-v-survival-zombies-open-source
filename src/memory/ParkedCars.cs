using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Saves;
using UltimoRefugio.Spawning;
using UltimoRefugio.Vehicles;

namespace UltimoRefugio.Memory
{
    /// <summary>
    /// Saca los coches de las plazas ocupadas al acercarse y recuerda los que el jugador ha
    /// conducido o movido, que vuelven donde quedaron.
    /// </summary>
    internal sealed partial class ParkedCars
    {
        private const float Show = 260f, Forget = 320f, Loose = 35f, Watch = 30f, Moved = 1.5f;
        private const int SpawnsPerUpdate = 20, MaxRecords = 400;
        private const float SyncReach = 150f;

        private readonly Dictionary<string, CarRecord> _records = new Dictionary<string, CarRecord>();
        private readonly Dictionary<string, Vehicle> _live = new Dictionary<string, Vehicle>();
        // Dónde apareció cada uno, para notar si lo han empujado.
        private readonly Dictionary<string, Vector3> _rest = new Dictionary<string, Vector3>();
        // Última vez que se tocó cada registro: si se llena el tope, se olvidan los más antiguos.
        private readonly Dictionary<string, int> _touched = new Dictionary<string, int>();
        private readonly Fuel _fuel;
        private readonly VehicleDamage _damage;
        private readonly ForgottenZones _zones;
        private readonly ParkingSlots _slots;
        private readonly Grounding _grounding;
        // Creados lejos y pendientes de apoyar en el suelo.
        private readonly HashSet<string> _floating = new HashSet<string>();
        // Cómo apareció cada coche sin registro, para notar si lo han estropeado sin moverlo.
        private readonly Dictionary<string, CarState> _baseline = new Dictionary<string, CarState>();

        public ParkedCars(Fuel fuel, VehicleDamage damage, ForgottenZones zones, ParkingSlots slots,
            Grounding grounding)
        {
            _grounding = grounding;
            _fuel = fuel;
            _damage = damage;
            _zones = zones;
            _slots = slots;
        }

        /// <summary>Id del coche personal, que nunca se descarta del registro.</summary>
        public Func<string> Pinned { get; set; }

        /// <summary>Ids con mejoras pagadas: tampoco se descartan.</summary>
        public Func<string, bool> Upgraded { get; set; }

        public string SaveLine => "cars=" + string.Join(",", _records.Values.Select(r => r.Serialize()));

        /// <summary>Coche en el que se va, para volver a reconocerlo al cargar.</summary>
        public string CurrentLine => "incar=" + (IdOf(Game.Player.Character.CurrentVehicle) ?? "");

        /// <param name="photo">Ids que solo están por haber estado cerca al guardar.</param>
        public void Load(IEnumerable<string> used, IEnumerable<string> photo)
        {
            _slots.Load();
            if (!_slots.Loaded) UltimoRefugio.Ui.Notices.Info("Falta el archivo de plazas: no habrá coches aparcados.");
            foreach (var record in used.Select(CarRecord.Parse).Where(r => r != null)) _records[record.Id] = record;
            foreach (var id in photo.Where(_records.ContainsKey)) _photo.Add(id);
        }

        /// <summary>El coche en el que va el jugador pasa a ser el registrado con ese id.</summary>
        public void Attach(string current)
        {
            var ride = Game.Player.Character.CurrentVehicle;
            if (ride != null && !string.IsNullOrEmpty(current) && _records.ContainsKey(current))
            {
                _live[current] = ride;
                ride.IsPersistent = true;
                Condition(current, ride);
            }
        }

        public int Count => _records.Count;

        /// <summary>Al guardar: anota dónde está ahora cada coche vivo, aunque el jugador se haya alejado de él.</summary>
        public void Sync(Ped player)
        {
            Track(player);
            foreach (var pair in _live.Where(p => p.Value.Exists() && p.Value != player.CurrentVehicle && !p.Value.IsPositionFrozen
                         && p.Value.Position.DistanceTo(player.Position) < SyncReach).ToList())
                if (_records.ContainsKey(pair.Key)
                    || _rest.TryGetValue(pair.Key, out var at) && pair.Value.Position.DistanceTo2D(at) > Moved)
                    Remember(pair.Key, pair.Value);
            // Los tiroteados de lejos, todavía quietos en su plaza.
            foreach (var pair in _live.ToList()) KeepIfDamaged(pair.Key, pair.Value);
        }

        /// <summary>Si ese sitio es de un coche recordado (donde está o de donde salió): ningún generador pone otro.</summary>
        public bool Claims(Vector3 at) => _records.Values.Any(r => r.Position.DistanceTo(at) < 2f
            || r.State is CarState s && System.Math.Abs(s.OriginX - at.X) < 1.5f && System.Math.Abs(s.OriginY - at.Y) < 1.5f);

        private void KeepIfDamaged(string id, Vehicle vehicle)
        {
            if (!_records.ContainsKey(id) && vehicle.Exists() && _baseline.TryGetValue(id, out var before)
                && CarStateReader.Read(vehicle).Worsened(before)) Remember(id, vehicle);
        }

        // Lo que le haya pasado desde la última vez que se estuvo al lado.
        private void KeepOnUnload(string id, Vehicle vehicle)
        {
            if (!vehicle.Exists() || !_records.TryGetValue(id, out var record)) { KeepIfDamaged(id, vehicle); return; }
            var at = record.Position;
            Remember(id, vehicle);
            // Sin suelo cargado puede haber caído: entonces se conserva el sitio anterior.
            if (record.Position.Z < at.Z - 5f) record.Position = at;
        }

        public void Update(Ped player)
        {
            Track(player);
            ClearStrays(player);
            Stream(player);
        }

        public void Clear()
        {
            var ride = Game.Player.Character.CurrentVehicle;
            foreach (var vehicle in _live.Values.Where(v => v.Exists() && v != ride)) vehicle.Delete();
            _live.Clear();
            _baseline.Clear();
        }

        /// <summary>Id con el que el mundo recuerda este vehículo; nulo si aún no está registrado.</summary>
        public string IdOf(Vehicle vehicle) => vehicle == null ? null
            : _live.Where(p => p.Value.Exists() && p.Value.Handle == vehicle.Handle).Select(p => p.Key).FirstOrDefault();

        /// <summary>Si el mundo lo recuerda porque el jugador lo ha conducido o movido: no se borra ni se expulsa.</summary>
        public bool IsMoved(Vehicle vehicle)
        {
            string id = IdOf(vehicle);
            return id != null && _records.ContainsKey(id);
        }

        /// <summary>Apunta un vehículo de cualquier origen que el jugador ha movido; desde ahora se recuerda y reaparece donde quedó.</summary>
        public bool Adopt(Vehicle vehicle)
        {
            if (vehicle == null || !vehicle.Exists()) return false;
            string known = IdOf(vehicle);
            // Uno que solo estaba en la foto y ahora se ha movido pasa a ser del jugador.
            if (known != null)
            {
                if (_photo.Remove(known)) Remember(known, vehicle);
                return false;
            }
            string id = PersistentId.New('m');
            _live[id] = vehicle;
            _rest[id] = vehicle.Position;
            vehicle.IsPersistent = true;
            Remember(id, vehicle);
            return true;
        }

        /// <summary>El registro guardado de un coche (posición, estado); nulo si no se recuerda.</summary>
        public CarRecord Record(string id) => id != null && _records.TryGetValue(id, out var record) ? record : null;

        /// <summary>El coche vivo con ese id, o nulo si ahora no está en el mundo.</summary>
        public Vehicle Live(string id) => id != null && _live.TryGetValue(id, out var vehicle) && vehicle.Exists() ? vehicle : null;

        /// <summary>Anota el estado actual de un coche registrado (tras repararlo, p. ej.).</summary>
        public void Keep(Vehicle vehicle)
        {
            string id = IdOf(vehicle);
            if (id != null) Remember(id, vehicle);
        }

        /// <summary>Un vehículo creado fuera con id propio (misión): a partir de ahora es este y no se crea otro.</summary>
        public void Bind(string id, Vehicle vehicle)
        {
            _live[id] = vehicle;
            _rest[id] = vehicle.Position;
        }

        /// <summary>Cambia de sitio un coche recordado que no ha movido el jugador (viaje de misión saltado).</summary>
        public void Move(string id, Vector3 at, float heading)
        {
            if (!_records.TryGetValue(id, out var record)) return;
            record.Position = at;
            record.Heading = heading;
        }

        /// <summary>Olvida un id (destruido o retirado); la entidad, si sigue, la gestiona quien lo pide.</summary>
        public void Discard(string id)
        {
            _records.Remove(id);
            _photo.Remove(id);
            _touched.Remove(id);
            _live.Remove(id);
            _rest.Remove(id);
            _floating.Remove(id);
            _baseline.Remove(id);
        }

        private void Track(Ped player)
        {
            var ride = player.CurrentVehicle;
            if (ride != null)
            {
                string id = IdOf(ride);
                if (id == null)
                {
                    id = PersistentId.New('u');
                    _live[id] = ride;
                    ride.IsPersistent = true;
                }
                _photo.Remove(id);
                Remember(id, ride);
            }
            // Un coche empujado o ya recordado se anota allí donde esté.
            foreach (var pair in _live.Where(p => p.Value.Exists() && p.Value != ride
                         && p.Value.Position.DistanceTo(player.Position) < Watch).ToList())
                if (_records.ContainsKey(pair.Key)
                    || _rest.TryGetValue(pair.Key, out var at) && pair.Value.Position.DistanceTo2D(at) > Moved)
                    Remember(pair.Key, pair.Value);
                else KeepIfDamaged(pair.Key, pair.Value);
        }

        private void Remember(string id, Vehicle vehicle)
        {
            if (!_records.TryGetValue(id, out var record))
            {
                _records[id] = record = new CarRecord { Id = id };
                Trim(id);
            }
            _touched[id] = Game.GameTime;
            if (_photo.Contains(id) && _rest.TryGetValue(id, out var rest) && vehicle.Position.DistanceTo2D(rest) > Moved) _photo.Remove(id);
            record.Model = vehicle.Model.Hash;
            record.Position = vehicle.Position;
            record.Heading = vehicle.Heading;
            if (vehicle == Game.Player.Character.CurrentVehicle) record.Fuel = (int)(_fuel.Current(Game.Player.Character) ?? 0f);
            // También sin ir dentro: se puede repostar a pie o en un taller.
            else record.Fuel = (int)(_fuel.Known(vehicle) ?? (record.Fuel < 0 ? 20f : record.Fuel));
            record.Life = (int)_damage.Life(vehicle);
            record.Reinforced = Vehicles.VehicleDamage.Reinforced.Contains(vehicle.Handle);
            record.Paint = Vehicles.VehicleMods.PaintOf(vehicle);
            record.Look = LookOf(vehicle).Write();
            var state = CarStateReader.Read(vehicle);
            // El sitio de origen se fija una vez: es donde no debe volver a salir otro.
            var origin = _rest.TryGetValue(id, out var start) ? start : vehicle.Position;
            state.OriginX = record.State?.OriginX ?? origin.X;
            state.OriginY = record.State?.OriginY ?? origin.Y;
            state.Driven = record.State?.Driven == true || vehicle == Game.Player.Character.CurrentVehicle;
            record.State = state;
        }

        // Tope de registros: se olvida el más antiguo sin tocar (nunca el personal ni el que se conduce), y se anota.
        private void Trim(string keep)
        {
            while (_records.Count > MaxRecords)
            {
                string pinned = Pinned?.Invoke();
                var ride = Game.Player.Character.CurrentVehicle;
                string riding = ride == null ? null : IdOf(ride);
                string old = SceneRules.EvictionOrder(
                        _records.Keys.Where(k => k != keep && k != pinned && k != riding && !k.StartsWith("mision-") && Upgraded?.Invoke(k) != true),
                        _photo.Contains, k => _touched.TryGetValue(k, out int t) ? t : 0).FirstOrDefault();
                if (old == null) return;
                Diagnostics.StuckLog.Trace($"coches movidos: tope de {MaxRecords}, se olvida {old}");
                Diagnostics.Breadcrumb.Step("olvidar coche movido " + old);
                _records.Remove(old);
                _photo.Remove(old);
                _touched.Remove(old);
                if (_live.TryGetValue(old, out var vehicle) && vehicle.Exists())
                {
                    vehicle.IsPersistent = false;
                    vehicle.MarkAsNoLongerNeeded();
                }
                _live.Remove(old);
                _rest.Remove(old);
                _baseline.Remove(old);
            }
        }

        // Los aparcados del juego sobran: aquí solo hay los de la partida.
        private void ClearStrays(Ped player)
        {
            foreach (var pair in _live.Where(p => p.Value.Exists() && p.Value != player.CurrentVehicle && !_records.ContainsKey(p.Key)
                         && Config.CampZones.Blocked(p.Value.Position, Config.CampZones.Interior)).ToList())
            {
                pair.Value.Delete();
                _live.Remove(pair.Key);
                _rest.Remove(pair.Key);
            }
            foreach (var v in World.GetNearbyVehicles(player, Show))
                if (v.Exists() && !v.IsPersistent && v != player.CurrentVehicle && v.Speed < 1f
                    && (v.Driver == null || !v.Driver.Exists()) && (v.Model.IsCar || v.Model.IsBike))
                    v.Delete();
        }

        private void Stream(Ped player)
        {
            var focus = Outlook.Focus(player);
            foreach (var pair in _live.ToList())
            {
                if (pair.Value.Exists() && (pair.Value.Position.DistanceTo2D(player.Position) < Forget
                    || pair.Value.Position.DistanceTo2D(focus) < Forget)) continue;
                KeepOnUnload(pair.Key, pair.Value);
                if (pair.Value.Exists()) pair.Value.Delete();
                _live.Remove(pair.Key);
                _rest.Remove(pair.Key);
            }
            foreach (var vehicle in _live.Values)
                if (vehicle.Exists() && vehicle.IsPositionFrozen && vehicle.Position.DistanceTo(player.Position) < Loose)
                {
                    vehicle.IsPositionFrozen = false;
                    vehicle.IsVisible = true;
                    // Lo volcado o apoyado de lado se deja como estaba.
                    if (!SceneRules.Tilted(vehicle.Rotation.X, vehicle.Rotation.Y)) vehicle.PlaceOnGround();
                }
            foreach (var id in _floating.ToList())
                if (!_live.TryGetValue(id, out var waiting) || !waiting.Exists() || !waiting.IsPositionFrozen
                    || _grounding.Settle(waiting, id)) _floating.Remove(id);
            var saved = _records.Values.Where(r => r.Position.DistanceTo2D(focus) < Show)
                .Select(r => (r.Id, r.Model, r.Position, r.Heading));
            // En los campamentos no hay coches de plaza; los que tú dejes sí.
            var parked = _slots.Near(focus, Show).Where(s => !_records.ContainsKey(s.id)
                    && !Config.CampZones.Blocked(new Vector3(s.x, s.y, s.z)) && !Claims(new Vector3(s.x, s.y, s.z)))
                .Select(s => (Id: s.id, Model: Function.Call<int>(Hash.GET_HASH_KEY, s.modelo),
                    Position: new Vector3(s.x, s.y, s.z), Heading: s.rumbo));
            var wanted = saved.Concat(parked)
                .Where(c => !_live.ContainsKey(c.Id) && c.Position.DistanceTo(player.Position)
                    // En negro (al cargar) lo recordado vuelve aunque esté al lado: si no, tu coche faltaría.
                    > (GTA.UI.Screen.IsFadedOut && _records.ContainsKey(c.Id) ? 1.5f : 6f))
                .OrderBy(c => _records.ContainsKey(c.Id) ? 0 : 1).ThenBy(c => c.Position.DistanceTo2D(focus))
                .Take(SpawnsPerUpdate * 3).ToList();
            int spawned = 0;
            foreach (var car in wanted)
            {
                if (spawned >= SpawnsPerUpdate) return;
                // Sin sitio en el juego, lo lejano cede el suyo a lo cercano.
                // Lo movido por el jugador no espera: si no hay hueco, se reintenta en la siguiente pasada.
                // Antes que cualquier coche de plaza o movido, se descartan los de escenario.
                // Lo del jugador puede usar el hueco que el decorado deja libre.
                bool mine = _records.ContainsKey(car.Id);
                if (!Pools.SceneryVehicleRoom && !(mine && Pools.VehicleRoom) && !Scenario.ScenicCars.Shed(player.Position)
                    && !Evict(player, car.Position.DistanceTo2D(focus), mine)) return;
                if (TryPark(car.Id, car.Model, car.Position, car.Heading)) spawned++;
            }
        }

        private bool Evict(Ped player, float wanted, bool mine)
        {
            // Nunca se expulsa un coche recordado (movido por el jugador): antes cualquier otro.
            var far = _live.Where(p => p.Value.Exists() && p.Value != player.CurrentVehicle && !_records.ContainsKey(p.Key))
                .OrderByDescending(p => p.Value.Position.DistanceTo2D(player.Position)).FirstOrDefault();
            if (far.Value == null || far.Value.Position.DistanceTo2D(player.Position) <= wanted + 20f && !mine) return false;
            // Estropeado sin que se apuntara: pasa a ser recordado y ya no se expulsa.
            KeepIfDamaged(far.Key, far.Value);
            if (_records.ContainsKey(far.Key)) return false;
            far.Value.Delete();
            _live.Remove(far.Key);
            _rest.Remove(far.Key);
            return true;
        }

        /// <summary>Zonas donde ahora no se puede aparecer (bajo un camión y su escolta).</summary>
        public Func<Vector3, bool> Avoid { get; set; }

        // exact: al cargar, antes de colocar al jugador; el sitio ya está despejado y nada lo veta.
        private bool TryPark(string id, int hash, Vector3 at, float heading, bool exact = false)
        {
            // Tras recargar scripts o cargar partida el coche guardado puede seguir en el mundo sin registro: se vuelve a enlazar, no se duplica.
            if (_records.ContainsKey(id))
                foreach (var ghost in World.GetNearbyVehicles(at, 3f))
                    if (ghost.Exists() && ghost.Model.Hash == hash && IdOf(ghost) == null && ghost != Game.Player.Character.CurrentVehicle
                        && (ghost.Driver == null || !ghost.Driver.Exists()))
                    {
                        ghost.IsPersistent = true;
                        _live[id] = ghost;
                        _rest[id] = ghost.Position;
                        Condition(id, ghost);
                        return true;
                    }
            var model = new Model(hash);
            // Barcos, aviones y remolques que el juego pone en algunas plazas se omiten.
            // Lo que el jugador usó (también barcos o helicópteros) vuelve sea lo que sea.
            if (!model.IsValid || !(_records.ContainsKey(id) ? model.IsVehicle : model.IsCar || model.IsBike || model.IsQuadBike)) return false;
            if (!exact && (Spawn.InFace(at) || Avoid != null && Avoid(at) || Function.Call<bool>(Hash.IS_ANY_VEHICLE_NEAR_POINT, at.X, at.Y, at.Z, 1.5f))
                || !model.Request(500)) return false;
            var vehicle = World.CreateVehicle(model, at, heading);
            model.MarkAsNoLongerNeeded();
            if (vehicle == null || !vehicle.Exists()) return false;
            vehicle.IsPersistent = true;
            // A lo lejos no hay suelo cargado: espera quieto en su plaza.
            if (exact || at.DistanceTo(Game.Player.Character.Position) > Loose)
            {
                vehicle.PositionNoOffset = at;
                vehicle.IsPositionFrozen = true;
                if (!_records.ContainsKey(id) && !_grounding.Settle(vehicle, id)) _floating.Add(id);
            }
            _live[id] = vehicle;
            _rest[id] = vehicle.Position;
            Pools.AddVehicle();
            Condition(id, vehicle);
            _baseline[id] = CarStateReader.Read(vehicle);
            if (_records.ContainsKey(id)) Diagnostics.StuckLog.Trace($"coche repuesto {id} en ({at.X:0},{at.Y:0},{at.Z:0})");
            return true;
        }

        // Lo usado conserva su estado; lo demás depende de su plaza, siempre igual.
        private void Condition(string id, Vehicle vehicle)
        {
            if (_records.TryGetValue(id, out var record))
            {
                _fuel.Set(vehicle, record.Fuel);
                Pose(vehicle, record);
                _damage.Restore(vehicle, record.Life);
                // El juego reutiliza los handles: hay que quitarlo si no lo lleva.
                if (record.Reinforced) Vehicles.VehicleDamage.Reinforced.Add(vehicle.Handle);
                else Vehicles.VehicleDamage.Reinforced.Remove(vehicle.Handle);
                Vehicles.VehicleMods.Repaint(vehicle, record.Paint);
                if (record.State is CarState state) CarStateReader.Apply(vehicle, state);
                return;
            }
            var car = _slots.Find(id);
            if (car == null) return;
            _fuel.Set(vehicle, car.gasolina);
            if (car.estado == "roto") Wreck.Break(vehicle, _slots.Dice(id));
            else vehicle.DirtLevel = car.estado == "intacto" ? 2f : 10f;
        }
    }
}
