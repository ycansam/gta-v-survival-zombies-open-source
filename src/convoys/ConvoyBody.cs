using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Convoys
{
    /// <summary>El camión, su remolque, su carga y su escolta mientras están en el mundo.</summary>
    internal sealed class ConvoyBody
    {
        private readonly Vehicle _truck;
        private Vehicle _trailer;
        private Corridors _corridors;
        private Occupancy _occupancy;
        private bool _needTrailer;
        private readonly Ped _driver;
        private readonly Freight _freight = new Freight();
        private readonly Escort _escort = new Escort();
        // De noche, un segundo vehículo militar abre la marcha por delante.
        private Escort _vanguard;
        private int _vanguardAt, _vanguardTries;
        /// <summary>Quienes pueden ser atacados: los militares de la escolta y el conductor del camión.</summary>
        public IEnumerable<Ped> Soldiers => _escort.Soldiers.Concat(_vanguard?.Soldiers ?? new Ped[0]).Concat(_driver != null && _driver.Exists() && !_driver.IsDead
            ? new[] { _driver } : new Ped[0]);
        public Ped Gunner => (_escort.Firing ?? _vanguard?.Firing) is Ped p && p.Exists() && !p.IsDead ? p : null;
        private readonly Hitch _hitch = new Hitch();
        private Orders _orders;
        private Arbiter _arbiter;
        private bool _hold, _leaving;
        private Cargo _cargo;
        private RelationshipGroup _group;

        private ConvoyBody(Vehicle truck, Vehicle trailer, Ped driver, Corridors corridors, Occupancy occupancy)
        {
            _truck = truck;
            _trailer = trailer;
            _driver = driver;
            _corridors = corridors;
            _occupancy = occupancy;
            Assemble();
        }

        // Los sentidos y el piloto automático conocen el remolque: si cambia, se vuelven a montar.
        private void Assemble()
        {
            var truck = _truck;
            var trailer = _trailer;
            var driver = _driver;
            var corridors = _corridors;
            var occupancy = _occupancy;
            var probe = new Probe(truck, trailer, () => _escort.Handle, () => _vanguard?.Handle ?? 0);
            var fan = new Fan(probe, truck, trailer);
            _orders = new Orders(driver, truck);
            var recover = new Recover(truck, trailer, probe, fan.Nose, fan.Tail);
            _arbiter = new Arbiter(truck, trailer, _orders, new PathSweep(probe, truck, fan.Nose), fan, recover,
                corridors, occupancy, _escort, new Turnaround(truck, trailer, probe), new Ghost(truck, trailer, probe));
        }

        public Vector3 Position => _truck.Position;
        public Vector3 Forward => _truck.ForwardVector;

        /// <summary>Quieto a propósito.</summary>
        public bool Held => _hold;

        public float Speed => _truck.Speed;

        // Blindado mientras lo lleva su conductor: los infectados no le rompen puertas ni lo abollan. Si lo matan (un asalto), deja de estarlo.
        private static readonly HashSet<int> Armored = new HashSet<int>();
        private bool _armored;

        public static bool IsArmored(Vehicle vehicle) => vehicle != null && Armored.Contains(vehicle.Handle);

        private int _slipLogAt;

        // En marcha nunca derrapa ni lleva el freno de mano: si el camión se desliza de lado, se le quita velocidad hasta que agarra.
        private void NoDrift()
        {
            if (!_truck.Exists() || _truck.Speed < 3f) return;
            foreach (var vehicle in new[] { _truck, _trailer })
            {
                if (vehicle == null || !vehicle.Exists()) continue;
                Function.Call(Hash.SET_VEHICLE_HANDBRAKE, vehicle, false);
                Function.Call(Hash.SET_VEHICLE_REDUCE_GRIP, vehicle, false);
            }
            var velocity = _truck.Velocity;
            velocity.Z = 0f;
            var forward = _truck.ForwardVector;
            forward.Z = 0f;
            if (velocity.Length() < 3f || forward.Length() < 0.1f) return;
            // Ángulo con el coseno acotado: con vectores casi paralelos el coseno pasa de 1 y el ángulo salía NaN,
            // que no es «<7°» ni «>100°», y se frenaba el camión en cada fotograma (se quedaba parado en una curva sencilla).
            float cos = Vector3.Dot(velocity, forward) / (velocity.Length() * forward.Length());
            if (float.IsNaN(cos)) return;
            float slip = (float)(System.Math.Acos(System.Math.Max(-1f, System.Math.Min(1f, cos))) * 180.0 / System.Math.PI);
            if (slip < 7f || slip > 100f) return;
            Function.Call(Hash.SET_VEHICLE_FORWARD_SPEED, _truck, _truck.Speed * 0.94f);
            if (Game.GameTime >= _slipLogAt)
            {
                _slipLogAt = Game.GameTime + 3000;
                Diagnostics.StuckLog.Add(_truck.Position, $"[{Tag}] derrape de {slip:0}° a {_truck.Speed:0.0} m/s: se le quita velocidad");
            }
        }

        private void Armor(bool on)
        {
            if (on == _armored) return;
            _armored = on;
            foreach (var vehicle in new[] { _truck, _trailer })
            {
                if (vehicle == null || !vehicle.Exists()) continue;
                // Inmune a explosiones y fuego de otros coches mientras lleva conductor; sin conductor, vulnerable.
                Function.Call(Hash.SET_ENTITY_PROOFS, vehicle, false, on, on, false, false, false, false, false);
                if (on) Armored.Add(vehicle.Handle);
                else Armored.Remove(vehicle.Handle);
            }
            Diagnostics.StuckLog.Add(_truck.Position, $"[{Tag}] camión {(on ? "blindado" : "sin blindaje (sin conductor)")}");
        }

        /// <summary>Para enlazar sus líneas en los logs.</summary>
        public string Tag
        {
            get => _arbiter.Tag;
            set => _arbiter.Tag = value;
        }

        private int _hitAt;

        /// <summary>Velocidad máxima de crucero ahora.</summary>
        public float Cap { set => _arbiter.Cap = value; }

        // Explosiones del jugador (C4, granadas, molotov): el camión es inmune a las de los coches del entorno, pero no a estas.
        // Cada una lo daña un tercio; a la tercera explota (hacen falta al menos 3 C4).
        private const int BlastsToDestroy = 3, BlastCoolMs = 700;
        private int _blasts, _blastAt;

        private void WatchBlasts()
        {
            int now = Game.GameTime;
            if (now < _blastAt || Destroyed || !_truck.Exists()) return;
            var at = _truck.Position;
            if (!Function.Call<bool>(Hash.IS_EXPLOSION_IN_SPHERE, -1, at.X, at.Y, at.Z, 9f)) return;
            if (Function.Call<int>(Hash.GET_OWNER_OF_EXPLOSION_IN_SPHERE, -1, at.X, at.Y, at.Z, 9f) != Game.Player.Character.Handle) return;
            _blastAt = now + BlastCoolMs;
            _blasts++;
            Escort.Provoke();
            float left = System.Math.Max(0f, 1000f * (1f - (float)_blasts / BlastsToDestroy));
            _truck.EngineHealth = left;
            _truck.BodyHealth = System.Math.Min(_truck.BodyHealth, left);
            if (_trailer != null && _trailer.Exists()) _trailer.BodyHealth = System.Math.Min(_trailer.BodyHealth, left);
            Function.Call(Hash.SET_VEHICLE_DAMAGE, _truck, 0f, 0f, 0.5f, 450f, 2.5f, true);
            Diagnostics.StuckLog.Add(at, $"[{Tag}] explosión del jugador sobre el camión ({_blasts}/{BlastsToDestroy})");
            if (_blasts < BlastsToDestroy) return;
            foreach (var vehicle in new[] { _truck, _trailer })
                if (vehicle != null && vehicle.Exists())
                    Function.Call(Hash.SET_ENTITY_PROOFS, vehicle, false, false, false, false, false, false, false, false);
            Function.Call(Hash.EXPLODE_VEHICLE, _truck, true, false);
        }

        // El jugador dispara al camión o a su escolta, o los apunta con el arma: las escoltas lo toman como objetivo.
        private void WatchPlayer()
        {
            var player = Game.Player;
            var parts = new Entity[] { _truck, _trailer }.Concat(Soldiers).Where(e => e != null && e.Exists()).ToList();
            foreach (var part in parts)
            {
                bool shot = Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, part, player.Character, true);
                if (shot) Function.Call(Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY, part);
                if (shot || _truck.Speed < 1f && Function.Call<bool>(Hash.IS_PLAYER_FREE_AIMING_AT_ENTITY, player, part))
                {
                    if (!Escort.Hostile) Diagnostics.StuckLog.Add(_truck.Position, $"[{Tag}] el jugador ataca el convoy: la escolta lo toma como objetivo prioritario");
                    Escort.Provoke();
                    return;
                }
            }
        }

        private bool _fallen;

        /// <summary>Una sola vez cuando el camión cae: la mercancía explota y los militares se van.</summary>
        public void OnDestroyed()
        {
            if (_fallen) return;
            _fallen = true;
            var at = _trailer != null && _trailer.Exists() ? _trailer.Position : _truck.Exists() ? _truck.Position : (Vector3?)null;
            if (at is Vector3 where)
            {
                Function.Call(Hash.ADD_EXPLOSION, where.X, where.Y, where.Z + 1f, 2, 1.5f, true, false, 0.8f);
                Diagnostics.StuckLog.Add(where, $"[{Tag}] camión destruido: la mercancía explota y la escolta se va");
            }
            _escort.Depart();
            _vanguard?.Depart();
        }

        /// <summary>El juego ha borrado el camión (o su conductor): no queda nada que conducir.</summary>
        public bool TruckGone => !_truck.Exists();

        /// <summary>Camión vivo con conductor vivo pero fuera de la cabina: se le vuelve a sentar. Verdadero si lo ha corregido.</summary>
        public bool Reseat()
        {
            if (Destroyed || _driver.IsInVehicle(_truck)) return false;
            _driver.SetIntoVehicle(_truck, VehicleSeat.Driver);
            Diagnostics.StuckLog.Add(_truck.Position, $"[{Tag}] conductor fuera de la cabina: se le vuelve a sentar");
            return true;
        }

        public int EscortLost => _escort.Lost;
        public float Engine => _truck.Exists() ? _truck.EngineHealth : 0f;
        public float Hull => _truck.Exists() ? _truck.BodyHealth : 0f;

        /// <summary>Los daños con los que se guardó.</summary>
        public void Damage(float engine, float hull, int escortLost)
        {
            if (engine > 0f) _truck.EngineHealth = engine;
            if (hull > 0f) _truck.BodyHealth = hull;
            _escort.Thin(escortLost);
        }

        /// <summary>Ya estaba destruido al guardar: queda el casco quemado, sin explosión a la vista ni aviso.</summary>
        public void Wreck()
        {
            _fallen = true;
            _freight.Delete();
            _escort.Delete();
            _driver?.Delete();
            Function.Call(Hash.EXPLODE_VEHICLE, _truck, false, true);
        }

        public bool Destroyed => !_truck.Exists() || _truck.IsDead || _driver == null || !_driver.Exists() || _driver.IsDead;

        /// <summary>Punto por el que no pasa, para buscar otra ruta; se entrega una sola vez.</summary>
        public Vector3? TakeBlocked() => _arbiter.TakeBlocked();
        public Vector3? TakeOnward() => _arbiter.TakeOnward();

        /// <summary>Cada fotograma: lo que va a mano (atravesar objetos) se mueve suave.</summary>
        public void Frame()
        {
            _arbiter.Frame();
            _escort.PassThrough(_truck, _trailer);
            _vanguard?.PassThrough(_truck, _trailer);
        }

        /// <summary>No hay manera y nadie lo ve: vuelve a ser un punto en el mapa.</summary>
        public bool Retire => _arbiter.Retire;

        public string Trace => (_hold ? "RETENIDO " : "") + $"rumbo={_truck.Heading:0} " + _arbiter.Trace + (_hitch.Loose ? " REMOLQUE-SUELTO" : "") + (_hitch.Lost > 0 ? $" perdidos={_hitch.Lost}" : "");

        public string Status => _arbiter.Status + (_hitch.Loose ? ", remolque suelto" : "") + (_hitch.Lost > 0 ? $" (perdido {_hitch.Lost})" : "");

        public IEnumerable<(Vector3 From, Vector3 To, Color Color)> Rays => _arbiter.Lines;

        public Vector3? Aim => _arbiter.Aim;

        /// <summary>Nulo mientras cargan los modelos o si el juego no tiene sitio.</summary>
        public static ConvoyBody Create(Cargo cargo, Vector3 at, float heading, RelationshipGroup group, Corridors corridors, Occupancy occupancy)
        {
            bool ready = Crew.Ready(cargo.Truck) & Crew.Ready(cargo.Trailer) & Crew.Ready(ConvoySettings.Trucker)
                & Crew.Ready(ConvoySettings.Refugee) & Escort.Ready;
            foreach (var crate in Freight.Crates) ready &= Crew.Ready(crate);
            if (!ready || !Pools.PedRoom || !Pools.VehicleRoom) return null;
            var forward = Roads.Along(heading);
            var truck = Crew.Vehicle(cargo.Truck, at, heading);
            if (truck == null) return null;
            var trailer = Crew.Vehicle(cargo.Trailer, at - forward * 9f, heading);
            if (trailer != null)
            {
                Function.Call(Hash.ATTACH_VEHICLE_TO_TRAILER, truck, trailer, 12f);
                Solid(trailer);
            }
            Solid(truck);
            var driver = Crew.Person(ConvoySettings.Trucker, at, group);
            driver?.SetIntoVehicle(truck, VehicleSeat.Driver);
            // Todo o nada: un camión sin conductor (o un conductor sin camión) no se deja en el mundo.
            if (driver == null || !truck.Exists() || !driver.IsInVehicle(truck))
            {
                Diagnostics.StuckLog.Add(at, $"creación incompleta del camión {cargo.Name} (camión {(truck.Exists() ? "sí" : "no")}, conductor {(driver != null ? "sí" : "no")}): se limpia");
                driver?.Delete();
                trailer?.Delete();
                truck.Delete();
                return null;
            }
            // Sin camionero el camión queda inútil: aguanta mucho más que un civil.
            driver.MaxHealth = 600;
            driver.Health = 600;
            driver.Armor = 100;
            var body = new ConvoyBody(truck, trailer, driver, corridors, occupancy) { _cargo = cargo, _group = group };
            if (trailer != null) body._freight.Fill(cargo.Load, trailer, group);
            body._escort.Spawn(at - forward * 35f, heading, truck, group);
            // El segundo vehículo (de noche) sale unos instantes después: en el mismo fotograma el juego lo daba sin plazas.
            if (Scenario.Night.Is) body._vanguardAt = Game.GameTime + 600;
            return body;
        }

        /// <summary>Primera orden al aparecer; después manda el árbitro.</summary>
        public void Drive(Vector3 target)
        {
            if (Destroyed || _hold) return;
            _orders.Cruise(target, ConvoySettings.Speed);
        }

        private bool Aboard => _escort.Aboard && (_vanguard == null || _vanguard.Aboard);

        /// <summary>Los vehículos del conjunto (para no tomarlos por obstáculos).</summary>
        public int[] Handles => new[] { _truck.Handle, _trailer != null && _trailer.Exists() ? _trailer.Handle : 0, _escort.Handle, _vanguard?.Handle ?? 0 };

        /// <summary>Para el camión sin bajar a la escolta (esperando sitio para colocarse).</summary>
        public void Halt()
        {
            if (Destroyed) return;
            if (!_hold) Diagnostics.StuckLog.Add(_truck.Position, $"[{Tag}] frenado y retenido");
            _hold = true;
            _leaving = false;
            _orders.Halt();
        }

        /// <summary>Lleva rato sin moverse sin motivo: se suelta y se le da la orden entera otra vez.</summary>
        public string Unstick()
        {
            string state = $"retenido={_hold} salida={_leaving} escolta={_escort.Aboard} {_arbiter.Status}";
            _hold = false;
            _leaving = false;
            _arbiter.Reset();
            return state;
        }

        /// <summary>Parado en su destino mientras descarga y carga.</summary>
        public void Hold()
        {
            if (Destroyed) return;
            if (!_hold) Diagnostics.StuckLog.Add(_truck.Position, $"[{Tag}] retenido: parado en su destino");
            _hold = true;
            _leaving = false;
            _orders.Halt();
            _escort.Guard(_truck);
            _vanguard?.Guard(_truck);
        }

        /// <summary>Sale de la parada hacia su siguiente punto.</summary>
        public void Release(bool escortFollows = true)
        {
            Diagnostics.StuckLog.Add(_truck.Position, $"[{Tag}] suelta (escolta sube {escortFollows}, a bordo {Aboard})");
            if (escortFollows)
            {
                // El camión no arranca hasta que el vehículo militar está listo: los militares tienen que subir.
                if (_trailer != null && _trailer.Exists()) _trailer.Repair();
                _escort.Follow(_truck);
                _vanguard?.Follow(_truck);
                if (!Aboard)
                {
                    _leaving = true;
                    return;
                }
            }
            _hold = false;
            _leaving = false;
            _arbiter.Reset();
        }

        /// <summary>Lo descargado se retira de la vista y lo nuevo se sube.</summary>
        public void Unload()
        {
            _freight.Delete();
            // Si llega sin remolque, pasa a cargar con uno nuevo enganchado.
            _needTrailer = !HasTrailer;
        }

        private bool HasTrailer => _trailer != null && _trailer.Exists() && !_trailer.IsDead
            && Function.Call<bool>(Hash.IS_VEHICLE_ATTACHED_TO_TRAILER, _truck);

        private void FitTrailer()
        {
            if (!Crew.Ready(_cargo.Trailer)) return;
            _needTrailer = false;
            if (_trailer != null && _trailer.Exists()) _trailer.Delete();
            var forward = _truck.ForwardVector;
            var trailer = Crew.Vehicle(_cargo.Trailer, _truck.Position - forward * 9f, _truck.Heading);
            if (trailer == null) { _needTrailer = true; return; }
            Function.Call(Hash.ATTACH_VEHICLE_TO_TRAILER, _truck, trailer, 12f);
            Solid(trailer);
            _trailer = trailer;
            _armored = false;
            Assemble();
            Diagnostics.StuckLog.Add(_truck.Position, $"[{Tag}] llega sin remolque: se le engancha uno nuevo y pasa a cargar");
        }

        public void Reload()
        {
            if (_trailer != null && _trailer.Exists()) _freight.Fill(_cargo.Load, _trailer, _group);
        }

        // Choques con algo: dónde, a qué velocidad y en qué modo, para ver con qué se golpea.
        private void LogHits()
        {
            int now = Game.GameTime;
            if (now < _hitAt) return;
            bool truck = Function.Call<bool>(Hash.HAS_ENTITY_COLLIDED_WITH_ANYTHING, _truck);
            bool trailer = _trailer != null && _trailer.Exists() && Function.Call<bool>(Hash.HAS_ENTITY_COLLIDED_WITH_ANYTHING, _trailer);
            if (!truck && !trailer) return;
            _hitAt = now + 2000;
            Diagnostics.StuckLog.Add(_truck.Position, $"[{Tag}] choque {(truck ? "camión" : "")}{(truck && trailer ? "+" : "")}{(trailer ? "remolque" : "")} v={_truck.Speed:0.0} rumbo={_truck.Heading:0} · {_arbiter.Status}{(_arbiter.Ahead != null ? " · obstáculo: " + _arbiter.Ahead : "")}");
        }

        private void SpawnVanguard()
        {
            var vanguard = new Escort { Mode = 0 };
            if (vanguard.Spawn(_truck.Position + _truck.ForwardVector * 40f, _truck.Heading, _truck, _group) && vanguard.Seats >= 4)
            {
                _vanguard = vanguard;
                _vanguardAt = 0;
                return;
            }
            // Sin plazas: se retira y se reintenta (máx. 3 veces).
            vanguard.Delete();
            _vanguardAt = ++_vanguardTries >= 3 ? 0 : Game.GameTime + 1500;
            Diagnostics.StuckLog.Add(_truck.Position, $"escolta delantera sin plazas (intento {_vanguardTries})");
        }

        public void Update(Vector3 target, IReadOnlyList<Ped> threats)
        {
            _freight.Update();
            WatchPlayer();
            WatchBlasts();
            Armor(!Destroyed);
            if (!Destroyed) NoDrift();
            if (Destroyed) return;
            if (_needTrailer) FitTrailer();
            _hitch.Update(_truck, _trailer);
            LogHits();
            _escort.Update(_truck, threats);
            if (_vanguardAt != 0 && Game.GameTime >= _vanguardAt) SpawnVanguard();
            _vanguard?.Update(_truck, threats);
            if (_leaving && Aboard)
            {
                _leaving = false;
                _hold = false;
                _arbiter.Reset();
            }
        }

        public void Delete()
        {
            Armor(false);
            _freight.Delete();
            _escort.Delete();
            _vanguard?.Delete();
            _driver?.Delete();
            _trailer?.Delete();
            _truck.Delete();
        }

        /// <summary>Conducción: se llama muchas veces por segundo.</summary>
        public void Steer(Vector3 target, Scenario.Corridor route, int planVersion, float end)
        {
            if (Destroyed || _hold) return;
            _arbiter.Tick(target, route, planVersion, end);
            _arbiter.LogChange();
        }

        // Que choque de verdad aunque el jugador esté lejos.
        private static void Solid(Vehicle vehicle)
        {
            Function.Call(Hash.SET_ENTITY_LOAD_COLLISION_FLAG, vehicle, true, 1);
            Function.Call((Hash)0xB088E9A47AE6EDD5UL, vehicle, true);
        }
    }
}
