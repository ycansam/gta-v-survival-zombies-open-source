using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Math;

namespace UltimoRefugio.Memory
{
    /// <summary>Los coches de la partida (coches.json), ordenados por zonas para buscarlos deprisa.</summary>
    internal sealed class ParkingSlots
    {
        private const float Cell = 60f;

        private readonly Dictionary<(int, int), List<ParkedSlot>> _grid = new Dictionary<(int, int), List<ParkedSlot>>();
        private readonly Dictionary<string, ParkedSlot> _byId = new Dictionary<string, ParkedSlot>();
        private readonly ForgottenZones _zones;
        private readonly string _plazas, _file;

        public ParkingSlots(string plazas, string file, ForgottenZones zones)
        {
            _plazas = plazas;
            _file = file;
            _zones = zones;
        }

        public bool Loaded => _grid.Count > 0;

        /// <summary>Lee la partida; si es nueva, genera todos sus coches y los escribe.</summary>
        public void Load()
        {
            _grid.Clear();
            _byId.Clear();
            var cars = WorldFile.Read<ParkedSlot>(_file, _zones.Seed);
            if (cars == null)
            {
                cars = ParkingGenerator.Generate(_plazas, _zones);
                if (cars.Count > 0) WorldFile.Write(_file, _zones.Seed, cars);
            }
            foreach (var car in cars)
            {
                var key = ((int)Math.Floor(car.x / Cell), (int)Math.Floor(car.y / Cell));
                if (!_grid.TryGetValue(key, out var list)) _grid[key] = list = new List<ParkedSlot>();
                list.Add(car);
                _byId[car.id] = car;
            }
        }

        public ParkedSlot Find(string id) => _byId.TryGetValue(id, out var car) ? car : null;

        /// <summary>Coches a menos de cierta distancia de un punto.</summary>
        public IEnumerable<ParkedSlot> Near(Vector3 center, float radius)
        {
            int cx = (int)Math.Floor(center.X / Cell), cy = (int)Math.Floor(center.Y / Cell);
            int reach = (int)Math.Ceiling(radius / Cell);
            for (int x = cx - reach; x <= cx + reach; x++)
            for (int y = cy - reach; y <= cy + reach; y++)
                if (_grid.TryGetValue((x, y), out var list))
                    foreach (var car in list.Where(c => center.DistanceTo2D(new Vector3(c.x, c.y, c.z)) < radius))
                        yield return car;
        }

        /// <summary>Azar fijo de un coche en esta partida, para sus desperfectos.</summary>
        public Random Dice(string id) => new Random(_zones.Seed ^ int.Parse(id.Substring(1)) * 104729);
    }
}
