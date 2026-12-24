using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Memory
{
    /// <summary>
    /// Todo lo que el jugador mueve del mundo se queda donde lo deja: vehículos de cualquier origen (empujados o conducidos,
    /// guardados por <see cref="ParkedCars"/>) y objetos del decorado (<see cref="MovedProps"/>). Los barridos preguntan aquí
    /// antes de borrar un vehículo.
    /// </summary>
    internal sealed class MovedThings
    {
        private const float Watch = 40f, Moved = 1.5f;
        private const int SweepMs = 500;

        private static Func<Vehicle, bool> _isMoved;
        private static Func<Vehicle, bool> _adopt;
        private static Func<Vector3, bool> _claimed;

        private readonly ParkedCars _cars;
        private readonly MovedProps _props;
        private Dictionary<int, (Vector3 At, CarState State)> _rest = new Dictionary<int, (Vector3, CarState)>();
        private int _next;

        public MovedThings(ParkedCars cars, MovedProps props)
        {
            _cars = cars;
            _props = props;
            _isMoved = cars.IsMoved;
            _adopt = cars.Adopt;
            _claimed = cars.Claims;
        }

        /// <summary>Zonas donde un vehículo no cuenta como movido por el jugador (bajo un camión de transporte y su escolta).</summary>
        public Func<Vector3, bool> Ignore { get; set; }

        /// <summary>Filtro común de los barridos: un vehículo movido por el jugador no se borra.</summary>
        public static bool Is(Vehicle vehicle) => vehicle != null && _isMoved != null && _isMoved(vehicle);

        /// <summary>Si ahí ya hay (o hubo) un vehículo recordado: los generadores no ponen otro.</summary>
        public static bool Claimed(Vector3 at) => _claimed != null && _claimed(at);

        /// <summary>Un vehículo que el jugador recibe (comprado): se recuerda aunque no lo haya movido aún.</summary>
        public static void Keep(Vehicle vehicle) => _adopt?.Invoke(vehicle);

        public int PropCount => _props.Count;

        /// <summary>Al guardar: la posición actual de los objetos movidos.</summary>
        public void Sync() => _props.Sync();

        /// <summary>Un objeto de un mapa externo que el jugador ha movido; el id es la clave estable de su colocación original.</summary>
        public bool AdoptMapProp(Prop prop, string placementId) => prop != null && prop.Exists() && !prop.IsPositionFrozen && _props.Adopt(prop, placementId);

        /// <summary>La colocación original de un mapa externo ya fue movida (su objeto vive ahora en otro sitio).</summary>
        public bool MapPropTaken(string placementId) => _props.Has(placementId);

        public string PropsLine => _props.SaveLine;

        public void LoadProps(IEnumerable<string> lines) => _props.Load(lines);

        /// <summary>Al cargar: los objetos movidos de alrededor, antes de colocar al jugador.</summary>
        public void RaiseProps(Vector3 around) => _props.Raise(around, SceneRules.RaiseRadius);

        public void Clear() => _props.Clear();

        /// <summary>Partida nueva: se olvidan los objetos movidos.</summary>
        public void ForgetProps() => _props.Reset();

        /// <summary>Un vehículo u objeto colocado por el mod que alguien ha movido pasa a recordarse; falso si no se pudo.</summary>
        public bool HandOff(Entity entity)
        {
            if (entity == null || !entity.Exists() || entity.IsPositionFrozen) return false;
            if (entity is Vehicle car)
            {
                var driver = car.Driver;
                // Si el barrido general ya lo adoptó, quien lo colocó tiene que soltarlo igual: si no, se duplica al cargar.
                return (driver == null || !driver.Exists()) && (_cars.IsMoved(car) || _cars.Adopt(car));
            }
            return entity is Prop prop && _props.Adopt(prop);
        }

        public void Update(Ped player)
        {
            _props.Update(player);
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + SweepMs;
            // Vehículos sin conductor que alguien ha empujado o destrozado: se apuntan como quedan.
            var seen = new Dictionary<int, (Vector3, CarState)>();
            foreach (var car in World.GetNearbyVehicles(player.Position, Watch))
            {
                if (!car.Exists() || car == player.CurrentVehicle || car.IsPositionFrozen) continue;
                if (!(car.Model.IsCar || car.Model.IsBike || car.Model.IsQuadBike) || _cars.IdOf(car) != null) continue;
                var driver = car.Driver;
                if (driver != null && driver.Exists()) continue;
                if (Ignore != null && Ignore(car.Position) || UltimoRefugio.Events.Bandits.BanditRemains.Owns(car)) continue;
                if (_rest.TryGetValue(car.Handle, out var first))
                {
                    seen[car.Handle] = first;
                    if (car.Position.DistanceTo2D(first.At) > Moved || CarStateReader.Read(car).Worsened(first.State)) _cars.Adopt(car);
                }
                else seen[car.Handle] = (car.Position, CarStateReader.Read(car));
            }
            _rest = seen;
        }
    }
}
