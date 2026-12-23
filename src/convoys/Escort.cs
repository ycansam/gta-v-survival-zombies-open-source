using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// El vehículo militar con torreta que no se separa del camión. Con el camión parado (carga o descarga) los
    /// militares se bajan y lo protegen a pie; el vehículo no arranca hasta que han vuelto a subir.
    /// </summary>
    internal sealed class Escort
    {
        private enum Phase { Driving, Guarding, Boarding }

        private const int Style = 44, FullAuto = unchecked((int)0xC6EE6B4C), Riders = 3, BoardMs = 15000, GraceMs = 5000;
        private const float ParkNear = 14f, ParkSide = 6f;
        private const float Strayed = 120f, Unnoticed = 150f, PostRadius = 7f, GuardRange = 175f;

        private Vehicle _car;
        private Ped _driver, _gunner;
        private readonly List<Ped> _riders = new List<Ped>();
        private readonly Dictionary<int, int> _aimed = new Dictionary<int, int>(), _seat = new Dictionary<int, int>();
        private readonly GuardDuty _duty = new GuardDuty();
        private static readonly HashSet<int> Members = new HashSet<int>();
        private readonly Dictionary<int, WeaponHash> _main = new Dictionary<int, WeaponHash>();
        private readonly HashSet<int> _dead = new HashSet<int>();
        private Phase _phase = Phase.Driving;

        /// <summary>Es un militar de una escolta (los infectados le hacen menos daño).</summary>
        /// <summary>Un militar suelto (de guardia en un muelle): mismo trato que la escolta.</summary>
        public static void Enlist(Ped soldier, WeaponHash weapon)
        {
            Members.Add(soldier.Handle);
            Toughen(soldier);
            soldier.Weapons.Give(weapon, 9999, true, true);
        }

        public static void Release(Ped soldier) => Members.Remove(soldier.Handle);

        /// <summary>
        /// Si el jugador ataca a un convoy (le dispara, le apunta mientras está parado), durante un rato todas las escoltas lo
        /// tratan como objetivo prioritario; siguen custodiando el camión, pero le disparan.
        /// </summary>
        public static int HostileUntil;
        public static bool Hostile => Game.GameTime < HostileUntil;
        public static void Provoke() => HostileUntil = Game.GameTime + 120000;

        /// <summary>Bandidos y asaltantes (se les dispara antes que a los infectados); lo rellena el juego cada fotograma.</summary>
        public static HashSet<int> Bandits = new HashSet<int>();

        /// <summary>0 el jugador (si es hostil); 1 bandidos; 2 el resto.</summary>
        public static int Rank(Ped target) => target.IsPlayer && Hostile ? 0 : Bandits.Contains(target.Handle) ? 1 : 2;

        public static bool IsMember(Ped ped) => ped != null && Members.Contains(ped.Handle);
        private int _target, _boardSince, _auditAt;

        /// <summary>Posición del vehículo; nulo si no existe.</summary>
        /// <summary>Cómo escolta: -1 detrás; 0 por delante (el segundo vehículo de la noche).</summary>
        public int Mode { get; set; } = -1;

        /// <summary>Plazas del vehículo (0 si no existe).</summary>
        public int Seats => _car != null && _car.Exists() ? Function.Call<int>(Hash.GET_VEHICLE_MAX_NUMBER_OF_PASSENGERS, _car) + 1 : 0;

        public Vector3? Position => _car != null && _car.Exists() ? _car.Position : (Vector3?)null;

        /// <summary>El vehículo está listo para salir: todos dentro (o no hay vehículo ni militares).</summary>
        // El camión nunca espera a quien no puede subir: sin vehículo, sin militares o sin conductor para el vehículo, sale solo.
        public bool Aboard => _car == null || !_car.Exists() || !Soldiers.Any() || !DriverAlive || _phase == Phase.Driving;

        private bool DriverAlive => _driver != null && _driver.Exists() && !_driver.IsDead;

        /// <summary>Se aparta hacia atrás para dejar sitio al camión.</summary>
        public void Back()
        {
            if (_phase == Phase.Driving && _driver != null && _driver.Exists() && !_driver.IsDead && _car.Exists())
                Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, _driver, _car, 3, 3000);
        }

        /// <summary>Quien está disparando ahora mismo; si nadie, nulo.</summary>
        public Ped Firing { get; private set; }

        /// <summary>Todos los militares vivos.</summary>
        public IEnumerable<Ped> Soldiers => new[] { _driver, _gunner }.Concat(_riders).Where(p => p != null && p.Exists() && !p.IsDead);

        /// <summary>El vehículo militar nunca choca con el camión ni su remolque: ni lo empuja ni se queda trabado. Cada fotograma.</summary>
        public void PassThrough(Vehicle truck, Vehicle trailer)
        {
            if (_car == null || !_car.Exists()) return;
            foreach (var other in new[] { truck, trailer })
                if (other != null && other.Exists()) Function.Call(Hash.SET_ENTITY_NO_COLLISION_ENTITY, _car, other, true);
        }

        public int Handle => _car != null && _car.Exists() ? _car.Handle : 0;

        public static bool Ready => Crew.Ready(ConvoySettings.Escort) & Crew.Ready(ConvoySettings.Soldier);

        public bool Spawn(Vector3 position, float heading, Vehicle truck, RelationshipGroup group)
        {
            _group = group;
            _car = Crew.Vehicle(ConvoySettings.Escort, position, heading);
            if (_car == null) return false;
            _driver = Crew.Person(ConvoySettings.Soldier, position, group);
            _gunner = Crew.Person(ConvoySettings.Soldier, position, group);
            _driver?.SetIntoVehicle(_car, VehicleSeat.Driver);
            int turret = -1;
            if (_gunner != null) turret = Arm(_gunner);
            Board(group);
            Equip(Soldiers.FirstOrDefault());
            int n = 0;
            foreach (var soldier in Soldiers)
            {
                // Artillero con ametralladora; el resto, fusil y escopeta a pares.
                _main[soldier.Handle] = soldier == _gunner ? WeaponHash.CombatMG : n++ % 2 == 0 ? WeaponHash.CarbineRifle : WeaponHash.PumpShotgun;
                Members.Add(soldier.Handle);
                Toughen(soldier);
                soldier.Weapons.Give(_main[soldier.Handle], 9999, true, true);
            }
            Diagnostics.StuckLog.Add(position, $"escolta {ConvoySettings.Escort}: torreta en asiento {turret}, {Function.Call<int>(Hash.GET_VEHICLE_MAX_NUMBER_OF_PASSENGERS, _car) + 1} plazas, {Soldiers.Count()} soldados");
            _size = Soldiers.Count();
            Follow(truck);
            return true;
        }

        private int _size;

        /// <summary>Militares de la dotación que ya no están.</summary>
        public int Lost => _car != null && _car.Exists() ? System.Math.Max(0, _size - Soldiers.Count()) : 0;

        /// <summary>Quita tantos pasajeros como bajas llevaba al guardar.</summary>
        public void Thin(int count)
        {
            foreach (var rider in Enumerable.Reverse(_riders).Take(count).ToList())
            {
                Members.Remove(rider.Handle);
                rider.Delete();
                _riders.Remove(rider);
            }
        }

        private int _fixedAt, _driveAt, _respawnAt;
        private bool _hurry;
        private RelationshipGroup _group;
        private Vector3? _parkSpot;
        private int _parkSince;

        /// <summary>El camión se para: el vehículo se acerca a su lado y los militares bajan a protegerlo a pie.</summary>
        public void Guard(Vehicle truck)
        {
            if (_phase != Phase.Driving || _car == null || !_car.Exists()) return;
            _phase = Phase.Guarding;
            _duty.Reset();
            _aimed.Clear();
            foreach (var soldier in Soldiers) _seat[soldier.Handle] = soldier.IsInVehicle(_car) ? (int)soldier.SeatIndex : -1;
            // Si ha quedado lejos, primero se arrima junto a la cabina; si está cerca, bajan ya.
            if (_car.Position.DistanceTo2D(truck.Position) > ParkNear && DriverAlive && _driver.IsInVehicle(_car))
            {
                var forward = truck.ForwardVector;
                var spot = truck.Position + new Vector3(forward.Y, -forward.X, 0f) * ParkSide;
                _parkSpot = spot;
                _parkSince = Game.GameTime;
                Function.Call(Hash.SET_VEHICLE_HANDBRAKE, _car, false);
                Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, _driver, _car, spot.X, spot.Y, spot.Z, 9f, 1, 0, 786603, 3f, 10f);
                return;
            }
            Dismount();
        }

        private void Dismount()
        {
            _parkSpot = null;
            Function.Call(Hash.SET_VEHICLE_HANDBRAKE, _car, true);
            foreach (var soldier in Soldiers)
                if (soldier.IsInVehicle(_car)) Function.Call(Hash.TASK_LEAVE_VEHICLE, soldier, _car, 0);
        }

        /// <summary>El camión sale: los militares suben y, con el conductor dentro, el vehículo arranca.</summary>
        public void Follow(Vehicle truck)
        {
            if (_car == null || !_car.Exists()) return;
            if (_parkSpot != null) { _parkSpot = null; Function.Call(Hash.SET_VEHICLE_HANDBRAKE, _car, false); }
            if (_phase == Phase.Guarding)
            {
                _phase = Phase.Boarding;
                _boardSince = Game.GameTime;
                // Antes de salir los militares dejan reparados el camión y su vehículo.
                foreach (var vehicle in new[] { truck, _car })
                    if (vehicle != null && vehicle.Exists()) { vehicle.Repair(); vehicle.EngineHealth = 1000f; }
                Diagnostics.StuckLog.Add(truck.Position, "escolta: repara camión, remolque y vehículo antes de salir");
                foreach (var soldier in Soldiers.OrderBy(s => s == _driver ? 0 : 1))
                {
                    if (soldier.IsInVehicle(_car)) continue;
                    int seat = _seat.TryGetValue(soldier.Handle, out int s) && s >= -1 ? s : 0;
                    Function.Call(Hash.CLEAR_PED_TASKS, soldier);
                    Function.Call(Hash.TASK_ENTER_VEHICLE, soldier, _car, BoardMs, seat, 2f, 1, 0);
                }
                return;
            }
            if (_phase == Phase.Boarding) return;
            Drive(truck);
        }

        private void Drive(Vehicle truck)
        {
            Function.Call(Hash.SET_VEHICLE_HANDBRAKE, _car, false);
            if (_driver == null || !_driver.Exists() || _driver.IsDead) return;
            // A su ritmo (algo más rápido que el camión); si se ha quedado atrás, acelera en proporción a lo lejos que está, con tope.
            float gap = _car.Position.DistanceTo(truck.Position);
            float speed = ConvoySettings.Speed + 8f + System.Math.Max(0f, System.Math.Min(22f, (gap - 40f) * 0.5f));
            _hurry = gap > 40f;
            _driveAt = Game.GameTime;
            Function.Call(Hash.TASK_VEHICLE_ESCORT, _driver, _car, truck, Mode, speed, Style, 30f, 0, 25f);
        }

        public void Update(Vehicle truck, IReadOnlyList<Ped> threats)
        {
            // Desaparecido del todo (destruido y retirado por el juego): vuelve a salir otro desde lejos.
            if (_car != null && !_car.Exists() && _phase == Phase.Driving && Game.GameTime >= _respawnAt) Revive(truck, Game.Player.Character.Position);
            if (_car == null || !_car.Exists()) return;
            int now = Game.GameTime;
            // Cada baja se apunta: hora, fase y cuántos infectados había cerca.
            foreach (var dead in new[] { _driver, _gunner }.Concat(_riders).Where(p => p != null && p.Exists() && p.IsDead && _dead.Add(p.Handle)))
                Diagnostics.StuckLog.Add(dead.Position, $"escolta: baja ({_phase}, {(dead == _gunner ? "artillero" : "soldado")}); infectados a <15 m: {threats.Count(t => t.Exists() && !t.IsDead && t.Position.DistanceTo(dead.Position) < 15f)}");
            // Aparcando junto al camión: al llegar (o a los 12 s, o si se queda parado) bajan.
            if (_parkSpot is Vector3 spotAt && _phase == Phase.Guarding)
            {
                bool arrived = _car.Position.DistanceTo2D(spotAt) < 5f || now - _parkSince > 12000 || now - _parkSince > 2500 && _car.Speed < 0.5f;
                if (!DriverAlive || arrived) Dismount();
                else return;
            }
            // Si el coche se queda sin vida, los militares lo reparan en el acto (con un respiro entre reparaciones).
            if (now >= _fixedAt && DriverAlive && (_car.Health < 150 || _car.EngineHealth < 150f || _car.PetrolTankHealth < 300f || _car.IsOnFire))
            {
                _fixedAt = now + 8000;
                _car.Repair();
                _car.EngineHealth = 1000f;
                _car.PetrolTankHealth = 1000f;
                Function.Call(Hash.STOP_ENTITY_FIRE, _car);
                Diagnostics.StuckLog.Add(_car.Position, "escolta: los militares reparan su vehículo al instante (sin vida)");
            }
            // Si el camión arranca sin que nadie lo haya avisado, también se sube.
            if (_phase == Phase.Guarding && truck.Speed > 3f) Follow(truck);
            if (_phase == Phase.Boarding)
            {
                var aboard = Soldiers.All(s => s.IsInVehicle(_car));
                // Con el conductor al volante basta una breve espera a los demás (no hace falta llenar el vehículo); sin conductor no se espera.
                bool driverIn = DriverAlive && _driver.IsInVehicle(_car);
                if (aboard || !DriverAlive || driverIn && now - _boardSince > GraceMs || now - _boardSince > BoardMs)
                {
                    // Los que no han llegado a tiempo se suben igualmente: el vehículo no espera para siempre.
                    foreach (var soldier in Soldiers.Where(s => !s.IsInVehicle(_car) && DriverAlive && s.Position.DistanceTo(_car.Position) < 15f))
                        soldier.SetIntoVehicle(_car, (VehicleSeat)(_seat.TryGetValue(soldier.Handle, out int s) ? s : 0));
                    _phase = Phase.Driving;
                    Drive(truck);
                }
                Firing = null;
                return;
            }
            var player = Game.Player.Character.Position;
            if (_phase == Phase.Driving)
            {
                float gap = _car.Position.DistanceTo(truck.Position);
                // Rezagado: más velocidad (se reenvía la orden con el nuevo ritmo), y de vuelta al ritmo normal al alcanzarlo.
                if (gap > 40f && now - _driveAt > 1500 || _hurry && gap < 28f && now - _driveAt > 1500) Drive(truck);
                // Destruido o demasiado lejos: aparece otro desde lejos, fuera de la vista, y viene acelerando.
                bool wrecked = _car.IsDead || !DriverAlive && !Soldiers.Any();
                if ((wrecked || gap > 260f) && now >= _respawnAt) Revive(truck, player);
            }
            // Primero los que están encima del camión (lo atacan); después los demás, del más cercano al camión al más lejano.
            float range = _phase == Phase.Guarding ? GuardRange : ConvoySettings.EscortRange;
            var center = _phase == Phase.Guarding ? truck.Position : _car.Position;
            var all = Hostile ? threats.Concat(new[] { Game.Player.Character }) : threats;
            var targets = all.Where(p => p.Exists() && !p.IsDead && p.Position.DistanceTo(center) < range)
                .OrderBy(Rank).ThenBy(p => p.Position.DistanceTo(truck.Position)).ToList();
            if (_phase == Phase.Guarding) Firing = _duty.Update(Soldiers.Where(s => !s.IsInVehicle(_car)), truck, targets, h => _main.TryGetValue(h, out var w) ? w : WeaponHash.CarbineRifle);
            else FireFromCar(targets);
            if (now >= _auditAt)
            {
                _auditAt = now + 2000;
                foreach (var soldier in Soldiers)
                {
                    bool assigned = _phase == Phase.Guarding ? _duty.Assigned(soldier) : soldier == _gunner ? _target != 0 : _aimed.ContainsKey(soldier.Handle);
                    if (!assigned && Function.Call<bool>(Hash.IS_PED_SHOOTING, soldier))
                        Diagnostics.StuckLog.Add(soldier.Position, $"escolta: dispara sin objetivo asignado ({_phase}, {(soldier == _gunner ? "artillero" : "soldado")})");
                }
            }
        }

        // En marcha: la torreta y los asientos disparan al más cercano al camión.
        private void FireFromCar(List<Ped> targets)
        {
            var prey = targets.FirstOrDefault();
            bool gunnerAlive = _gunner != null && _gunner.Exists() && !_gunner.IsDead;
            Firing = prey == null || !gunnerAlive ? null : _gunner;
            if (prey == null)
            {
                // Sin objetivos deja de disparar: la tarea anterior no se queda activa.
                if (_target != 0 && gunnerAlive) Function.Call(Hash.CLEAR_PED_TASKS, _gunner);
                _target = 0;
                foreach (var rider in _riders.Where(r => r.Exists() && !r.IsDead && _aimed.ContainsKey(r.Handle)))
                    Function.Call(Hash.CLEAR_PED_TASKS, rider);
                _aimed.Clear();
                return;
            }
            if (gunnerAlive && prey.Handle != _target)
            {
                _target = prey.Handle;
                Function.Call(Hash.TASK_VEHICLE_SHOOT_AT_PED, _gunner, prey, 20f);
            }
            int n = 0;
            foreach (var rider in _riders.Where(r => r.Exists() && !r.IsDead))
            {
                var mine = targets[n++ % targets.Count];
                if (_aimed.TryGetValue(rider.Handle, out int was) && was == mine.Handle) continue;
                _aimed[rider.Handle] = mine.Handle;
                Function.Call(Hash.TASK_VEHICLE_SHOOT_AT_PED, rider, mine, 20f);
            }
        }

        /// <summary>El camión ha caído: los militares suben (o van a pie hacia el vehículo) y se marchan por la carretera.</summary>
        public void Depart()
        {
            if (_car == null || !_car.Exists()) return;
            _phase = Phase.Driving;
            foreach (var soldier in Soldiers.Where(s => !s.IsInVehicle(_car)))
            {
                int seat = _seat.TryGetValue(soldier.Handle, out int s) && s >= -1 ? s : 0;
                if (soldier.Position.DistanceTo(_car.Position) < 12f) soldier.SetIntoVehicle(_car, (VehicleSeat)seat);
                else Function.Call(Hash.TASK_ENTER_VEHICLE, soldier, _car, 10000, seat, 2f, 1, 0);
            }
            Function.Call(Hash.SET_VEHICLE_HANDBRAKE, _car, false);
            if (DriverAlive) Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, _driver, _car, 22f, Style);
        }

        // Vuelve a sacar el vehículo con su dotación detrás (o delante) del camión, a unos 160–300 m y fuera de la vista del jugador.
        private void Revive(Vehicle truck, Vector3 player)
        {
            _respawnAt = Game.GameTime + 4000;
            foreach (float distance in new[] { 160f, 220f, 300f })
            {
                var guess = truck.Position + truck.ForwardVector * (Mode == 0 ? distance : -distance);
                var node = new OutputArgument();
                if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE, guess.X, guess.Y, guess.Z, node, 1, 3f, 0)) continue;
                var spot = node.GetResult<Vector3>();
                if (spot.DistanceTo(player) < 100f || spot.DistanceTo(truck.Position) < 120f) continue;
                if (Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, spot.X, spot.Y, spot.Z, 6f)) continue;
                Diagnostics.StuckLog.Add(spot, $"escolta: {(!_car.Exists() || _car.IsDead ? "destruida" : "demasiado lejos")}; sale otra a {distance:0} m del camión y acelera");
                // El anterior solo se retira si nadie lo ve (si está destruido y a la vista, se espera).
                if (_car.Exists() && _car.IsOnScreen) return;
                Delete();
                _riders.Clear();
                _dead.Clear();
                _seat.Clear();
                _aimed.Clear();
                _main.Clear();
                _phase = Phase.Driving;
                Spawn(spot, truck.Heading, truck, _group);
                return;
            }
        }

        public void Delete()
        {
            foreach (var s in new[] { _driver, _gunner }.Concat(_riders)) if (s != null) Members.Remove(s.Handle);
            _driver?.Delete();
            _gunner?.Delete();
            foreach (var rider in _riders) if (rider.Exists()) rider.Delete();
            _car?.Delete();
        }

        // Más militares en los asientos libres, con fusil: a pie lo usan.
        private void Board(RelationshipGroup group)
        {
            int seats = Function.Call<int>(Hash.GET_VEHICLE_MAX_NUMBER_OF_PASSENGERS, _car);
            for (int seat = 0; seat < seats && _riders.Count < Riders; seat++)
            {
                if (Function.Call<bool>(Hash.IS_TURRET_SEAT, _car, seat) || !_car.IsSeatFree((VehicleSeat)seat)) continue;
                var rider = Crew.Person(ConvoySettings.Soldier, _car.Position, group);
                if (rider == null) continue;
                rider.SetIntoVehicle(_car, (VehicleSeat)seat);
                rider.Weapons.Give(WeaponHash.CarbineRifle, 9999, true, true);
                Function.Call(Hash.SET_PED_FIRING_PATTERN, rider, FullAuto);
                _riders.Add(rider);
            }
        }

        // Al puesto de la torreta; si el vehículo no la tiene, de copiloto. Devuelve el asiento.
        private int Arm(Ped gunner)
        {
            int seats = Function.Call<int>(Hash.GET_VEHICLE_MAX_NUMBER_OF_PASSENGERS, _car);
            var turret = Enumerable.Range(0, seats).Where(i => Function.Call<bool>(Hash.IS_TURRET_SEAT, _car, i)).DefaultIfEmpty(-2).First();
            gunner.Weapons.Give(WeaponHash.MicroSMG, 9999, true, true);
            gunner.Weapons.Give(WeaponHash.CarbineRifle, 9999, true, true);
            gunner.SetIntoVehicle(_car, (VehicleSeat)System.Math.Max(0, turret));
            Function.Call(Hash.SET_PED_FIRING_PATTERN, gunner, FullAuto);
            return turret;
        }

        // Casco: el primer sombrero del modelo si no lo lleva ya. Lo que tiene el modelo se anota para ajustarlo.
        private static void Equip(Ped sample)
        {
            if (sample == null) return;
            int hats = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS, sample, 0);
            int worn = Function.Call<int>(Hash.GET_PED_PROP_INDEX, sample, 0);
            int vests = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, sample, 9);
            Diagnostics.StuckLog.Add(sample.Position, $"escolta equipo: sombreros {hats}, puesto {worn}, chalecos {vests}");
        }

        // Militares duros: mucha vida y armadura, buena puntería y sin caerse al suelo por un golpe.
        private static void Toughen(Ped soldier)
        {
            soldier.MaxHealth = 600;
            soldier.Health = 600;
            soldier.Armor = 100;
            soldier.Accuracy = 95;
            // Munición infinita y sin recargar: dispara casi todo el tiempo.
            Function.Call(Hash.SET_PED_INFINITE_AMMO_CLIP, soldier, true);
            Function.Call(Hash.SET_PED_SHOOT_RATE, soldier, 1000);
            Function.Call(Hash.SET_PED_COMBAT_ABILITY, soldier, 2);
            UltimoRefugio.Survivors.Tactics.Lively(soldier);
            Function.Call(Hash.SET_PED_COMBAT_RANGE, soldier, 2);
            Function.Call(Hash.SET_PED_CAN_RAGDOLL, soldier, false);
            // Casco puesto (el primero del modelo, si no lo lleva ya).
            if (Function.Call<int>(Hash.GET_PED_PROP_INDEX, soldier, 0) < 0 && Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS, soldier, 0) > 0)
                Function.Call(Hash.SET_PED_PROP_INDEX, soldier, 0, 0, 0, true);
        }
    }
}
