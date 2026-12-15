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
        // Esquiva vehículos y objetos y cambia de carril, sin atajos ni salirse de la calle.
        private const int Style = 4 | 8 | 32 | 524288;
        private const int GiveUp = 4;
        private const float Unnoticed = 150f;

        private readonly Vehicle _truck, _trailer;
        private readonly Ped _driver;
        private readonly Corridors _corridors;
        private readonly Freight _freight = new Freight();
        private readonly Escort _escort = new Escort();
        private readonly Hitch _hitch = new Hitch();
        private readonly Unstick _unstick = new Unstick();
        private readonly Passage _passage = new Passage();
        private readonly Probe _probe;
        private readonly Fan _fan;
        private readonly Governor _governor = new Governor();
        private readonly Pilot _pilot;
        private readonly Detour _detour = new Detour();
        private readonly Pusher _pusher = new Pusher();
        private readonly Bump _bump = new Bump();
        private int _depthAt;
        private bool _hold;
        private Cargo _cargo;
        private RelationshipGroup _group;
        private readonly Occupancy _occupancy;
        private Scenario.Corridor _route;
        private Vector3? _blocked;
        private int _reported;
        private Vector3 _lastAim;

        private ConvoyBody(Vehicle truck, Vehicle trailer, Ped driver, Corridors corridors, Occupancy occupancy)
        {
            _occupancy = occupancy;
            _truck = truck;
            _trailer = trailer;
            _driver = driver;
            _corridors = corridors;
            _probe = new Probe(truck, trailer, () => _escort.Handle);
            _fan = new Fan(_probe, truck, trailer);
            _pilot = new Pilot(_probe);
        }

        public Vector3 Position => _truck.Position;

        public bool Destroyed => !_truck.Exists() || _truck.IsDead || _driver == null || !_driver.Exists() || _driver.IsDead;

        /// <summary>Punto por el que no pasa, para buscar otra ruta; se entrega una sola vez.</summary>
        public Vector3? TakeBlocked()
        {
            var cut = _blocked;
            _blocked = null;
            return cut;
        }

        /// <summary>No hay manera y nadie lo ve: vuelve a ser un punto en el mapa.</summary>
        public bool Retire { get; private set; }

        public string Status => (_bump.Recent ? "choque" : _unstick.Backing ? "atasco" : _passage.Active ? "pasillo" : _pusher.Busy ? "embiste" : _detour.Busy ? "rodeo planeado" : _pilot.Busy ? "esquiva" : "ruta")
            + (_detour.Why != null ? $" [{_detour.Why}]" : "")
            + (_hitch.Loose ? ", remolque suelto" : "") + (_hitch.Lost > 0 ? $" (perdido {_hitch.Lost})" : "")
            + $" · v {_truck.Speed:0}/{_governor.Target:0} libre {_fan.FreeAhead:0} art {Articulation():0}° choques {_bump.Count}";

        public IEnumerable<(Vector3 From, Vector3 To, Color Color)> Rays => _fan.Rays().Concat(_pilot.Rays).Concat(_detour.Lines);

        public Vector3? Aim => _passage.Active ? _passage.Aim : _pusher.Busy ? _pusher.Aim : _detour.Busy ? _detour.Aim : _pilot.Busy ? _pilot.Aim : (Vector3?)null;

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
            var body = new ConvoyBody(truck, trailer, driver, corridors, occupancy) { _cargo = cargo, _group = group };
            if (trailer != null) body._freight.Fill(cargo.Load, trailer, group);
            body._escort.Spawn(at - forward * 35f, heading, truck, group);
            return body;
        }

        public void Drive(Vector3 target)
        {
            // En un carril o esquivando manda esa maniobra.
            if (Destroyed || _hold || _passage.Active || _pilot.Busy || _detour.Busy || _pusher.Busy) return;
            _lastAim = target;
            Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, _driver, _truck,
                target.X, target.Y, target.Z, ConvoySettings.Speed, Style, 20f);
        }

        /// <summary>Parado en su destino mientras descarga y carga.</summary>
        public void Hold()
        {
            if (Destroyed) return;
            _hold = true;
            Function.Call(Hash.BRING_VEHICLE_TO_HALT, _truck, 4f, 2500, false);
        }

        /// <summary>Sale de la parada hacia su siguiente punto.</summary>
        public void Release(Vector3 aim)
        {
            _hold = false;
            Resume(aim);
        }

        /// <summary>Lo descargado se retira de la vista y lo nuevo se sube.</summary>
        public void Unload() => _freight.Delete();

        public void Reload()
        {
            if (_trailer != null && _trailer.Exists()) _freight.Fill(_cargo.Load, _trailer, _group);
        }

        /// <summary>Su camino avanza: se le da el nuevo punto cuando el anterior ya queda lejos.</summary>
        public void Follow(Vector3 aim)
        {
            if (!_hold && aim.DistanceTo2D(_lastAim) > 40f) Drive(aim);
        }

        public void Update(Vector3 target, IReadOnlyList<Ped> threats)
        {
            _freight.Update();
            if (Destroyed) return;
            _hitch.Update(_truck, _trailer);
            _escort.Update(_truck, threats);
        }

        public void Delete()
        {
            _freight.Delete();
            _escort.Delete();
            _driver?.Delete();
            _trailer?.Delete();
            _truck.Delete();
        }

        /// <summary>Conducción: se llama muchas veces por segundo.</summary>
        public void Steer(Vector3 target, Scenario.Corridor route)
        {
            if (Destroyed || _hold) return;
            _route = route;
            _fan.Road = route;
            _fan.Scan();
            foreach (var hit in _fan.Hits()) _occupancy.MarkDisk(hit, 1.2f, Occupancy.SeenMs);
            if (!_unstick.Backing && !_passage.Active && !_pusher.Busy && _bump.Hit(_truck.Speed, _fan.FreeAhead))
            {
                // Lo que ha tocado y no vio queda apuntado; atrás y a replanificar.
                var ahead = _truck.ForwardVector;
                ahead.Z = 0f;
                ahead.Normalize();
                _occupancy.MarkDisk(_truck.Position + ahead * (_fan.Nose + 2f), 2f, Occupancy.MapMs);
                _pilot.Stop();
                _detour.Stop();
                _unstick.Back(_driver, _truck);
                _detour.Force(8000);
            }
            bool cruising = !_unstick.Backing && !_passage.Active && !_pilot.Busy && !_detour.Busy && !_pusher.Busy;
            if (cruising) _governor.Apply(_driver, _fan.FreeAhead, Articulation(), ConvoySettings.Speed);
            Decide(target);
        }

        private float Articulation()
        {
            if (_trailer == null || !_trailer.Exists()) return 0f;
            var a = _truck.ForwardVector;
            var b = _trailer.ForwardVector;
            return (float)(System.Math.Atan2(a.X * b.Y - a.Y * b.X, a.X * b.X + a.Y * b.Y) * 180.0 / System.Math.PI);
        }

        // Primero los carriles conocidos; fuera de ellos, rodear; y si no se mueve, atrás.
        private void Decide(Vector3 target)
        {
            if (!_unstick.Backing)
            {
                if (_passage.Active)
                {
                    if (_passage.Update(_driver, _truck)) Resume(target);
                }
                else if (_corridors.Ahead(_truck.Position + _truck.ForwardVector * 4f, _truck.ForwardVector) is var (lane, sign))
                {
                    _pilot.Stop();
                    _detour.Stop();
                    _pusher.Stop();
                    _passage.Begin(lane, sign);
                    _passage.Update(_driver, _truck);
                }
                else
                {
                    if (!_pilot.Busy && !_detour.Busy && _pusher.Update(_driver, _truck, _fan)) Resume(target);
                    if (!_pusher.Busy && !_pilot.Busy && _detour.Update(_driver, _truck, _fan, _occupancy, _route, target)) Resume(target);
                    if (!_pusher.Busy && !_detour.Busy)
                    {
                        if (_pilot.Update(_driver, _truck)) Resume(target);
                        if (_pilot.NoWay) Report(_pilot.Obstacle);
                        BlindAlley();
                    }
                }
            }
            if (!_unstick.Update(_driver, _truck))
            {
                if (_unstick.Tries >= 2) Report(_truck.Position + _truck.ForwardVector * 18f);
                if (_unstick.Tries >= GiveUp && !_truck.IsOnScreen
                    && _truck.Position.DistanceTo(Game.Player.Character.Position) > Unnoticed) Retire = true;
                return;
            }
            _pilot.Stop();
            _detour.Stop();
            _pusher.Stop();
            _passage.Reorder();
            Resume(target);
        }

        // Sin rodeo y con mucho fondo detrás (una casa, un muro largo): no se espera a atascarse, se avisa ya.
        private void BlindAlley()
        {
            if (_detour.Why == null || _fan.FreeAhead > 90f || Game.GameTime < _depthAt) return;
            _depthAt = Game.GameTime + 2000;
            var forward = _truck.ForwardVector;
            var hit = _truck.Position + forward * (_fan.FreeAhead + 4f);
            if (Depth.Behind(_truck, hit, forward) > 10f) Report(hit);
        }

        // Como mucho un corte cada pocos segundos.
        private void Report(Vector3 at)
        {
            if (Game.GameTime < _reported) return;
            _reported = Game.GameTime + 10000;
            _blocked = at;
        }

        private void Resume(Vector3 target)
        {
            _governor.Forget();
            Drive(target);
            _escort.Follow(_truck);
        }

        // Que choque de verdad aunque el jugador esté lejos.
        private static void Solid(Vehicle vehicle)
        {
            Function.Call(Hash.SET_ENTITY_LOAD_COLLISION_FLAG, vehicle, true, 1);
            Function.Call((Hash)0xB088E9A47AE6EDD5UL, vehicle, true);
        }
    }
}
