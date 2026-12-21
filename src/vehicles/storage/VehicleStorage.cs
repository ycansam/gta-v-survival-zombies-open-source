using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using UltimoRefugio.Items;
using UltimoRefugio.Memory;
using UltimoRefugio.Resources;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Vehicles
{
    /// <summary>
    /// Contenido del maletero y del interior de cada coche. Sale de la semilla de la partida y la clave del coche, así que
    /// siempre es el mismo; solo se guardan los contenedores que el jugador ha cambiado (y el del coche personal).
    /// </summary>
    internal sealed class VehicleStorage
    {
        private const int MaxModified = 300;
        private const string Prefix = "stash:";
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private readonly ParkedCars _parked;
        private readonly Community _community;
        private readonly Inventory _inventory;
        private readonly Func<int> _seed;
        private readonly Func<string> _personalId;
        private readonly Dictionary<string, SlotInventory> _boxes = new Dictionary<string, SlotInventory>();
        // Contenedores cambiados y cuándo (orden de uso, para descartar los más antiguos).
        private readonly Dictionary<string, int> _modified = new Dictionary<string, int>();
        private readonly HashSet<string> _visited = new HashSet<string>();
        private int _stamp;

        public VehicleStorage(ParkedCars parked, Community community, Inventory inventory, Func<int> seed, Func<string> personalId)
        {
            _parked = parked;
            _community = community;
            _inventory = inventory;
            _seed = seed;
            _personalId = personalId;
        }

        /// <summary>Contenedor de la zona (maletero o interior); nulo si el vehículo no la tiene.</summary>
        public SlotInventory Get(Vehicle vehicle, VehicleZone zone)
        {
            if (zone != VehicleZone.Trunk && zone != VehicleZone.Cabin) return null;
            if (zone == VehicleZone.Cabin && !VehicleClassSpace.HasCabin(vehicle.ClassType)) return null;
            string car = StorageKey.Of(vehicle, _parked);
            string key = KeyOf(car, zone);
            if (!_boxes.TryGetValue(key, out var box))
            {
                UltimoRefugio.Diagnostics.Breadcrumb.Step("coche: generar contenido " + key);
                _boxes[key] = box = Generate(vehicle, zone, car);
            }
            // Conserva la habilidad de saqueador: un material extra la primera vez que se registra en la sesión.
            if (_visited.Add(key) && _community.Has(Skill.Saqueador)) _inventory.Materials += 1;
            return box;
        }

        /// <summary>Marca como cambiado el contenedor para que se guarde.</summary>
        public void MarkModified(Vehicle vehicle, VehicleZone zone)
        {
            string key = KeyOf(StorageKey.Of(vehicle, _parked), zone);
            if (!_boxes.ContainsKey(key)) return;
            _modified[key] = ++_stamp;
            Trim();
        }

        public IEnumerable<string> SaveLines => _modified.Keys.Where(_boxes.ContainsKey).Select(key =>
        {
            var box = _boxes[key];
            return Prefix + key + "=" + box.Size + ";" + box.MaxWeight.ToString("0.##", Invariant) + ";"
                + string.Join(",", ItemSerializer.WriteAll(box));
        });

        /// <summary>Lee los contenedores guardados; las partidas antiguas no tienen ninguno.</summary>
        public void Load(Dictionary<string, string> data)
        {
            _boxes.Clear();
            _modified.Clear();
            _visited.Clear();
            foreach (var pair in data.Where(p => p.Key.StartsWith(Prefix, StringComparison.Ordinal)))
            {
                var parts = pair.Value.Split(new[] { ';' }, 3);
                if (parts.Length < 2 || !int.TryParse(parts[0], out int size) || size <= 0 || size > 64
                    || !float.TryParse(parts[1], NumberStyles.Float, Invariant, out float kg)) continue;
                var box = new SlotInventory(size, kg);
                if (parts.Length == 3)
                    foreach (var text in parts[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var stack = ItemSerializer.Read(text);
                        if (stack != null) box.TryAdd(stack);
                    }
                string key = pair.Key.Substring(Prefix.Length);
                _boxes[key] = box;
                _modified[key] = ++_stamp;
            }
        }

        private static string KeyOf(string car, VehicleZone zone) => car + ":" + (zone == VehicleZone.Trunk ? "T" : "C");

        private SlotInventory Generate(Vehicle vehicle, VehicleZone zone, string car)
        {
            var type = vehicle.ClassType;
            var (slots, kg) = zone == VehicleZone.Trunk ? VehicleClassSpace.Trunk(type)
                : (VehicleClassSpace.CabinSlots, VehicleClassSpace.CabinKg);
            var box = new SlotInventory(slots, kg);
            var random = new Random(_seed() ^ (int)StorageKey.Fnv1a(car) ^ (int)zone);
            var roller = new LootRoller(() => random.NextDouble());
            var place = VehicleLootPlace.Of(vehicle);
            bool special = place == LootPlace.CarAmbulance || place == LootPlace.CarPolice || place == LootPlace.CarMilitary;
            int rolls = zone == VehicleZone.Trunk ? random.Next(1, 5) : random.Next(0, 4);
            for (int i = 0; i < rolls; i++)
            {
                var stack = roller.Roll(zone == VehicleZone.Trunk && !special ? LootPlace.CarTrunk : place, 0.2f);
                if (stack != null) box.TryAdd(stack);
            }
            return box;
        }

        // Pasado el tope se olvidan los cambios más antiguos, nunca los del coche personal.
        private void Trim()
        {
            string mine = _personalId();
            while (_modified.Count > MaxModified)
            {
                var oldest = _modified.Where(p => mine == null || !p.Key.StartsWith(mine + ":", StringComparison.Ordinal))
                    .OrderBy(p => p.Value).Select(p => p.Key).FirstOrDefault();
                if (oldest == null) return;
                _modified.Remove(oldest);
                _boxes.Remove(oldest);
            }
        }
    }
}
