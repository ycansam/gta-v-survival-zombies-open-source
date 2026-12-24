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
        private readonly ParkedCars _parked;
        private readonly Community _community;
        private readonly Inventory _inventory;
        private readonly Func<int> _seed;
        private readonly StashBook _book;
        private readonly HashSet<string> _rewarded = new HashSet<string>();
        private static readonly VehicleZone[] Compartments =
            { VehicleZone.Trunk, VehicleZone.Cabin, VehicleZone.Glovebox, VehicleZone.RearSeats, VehicleZone.Engine };
        // Coches abiertos en la sesión, por handle: un coche suelto cambia de clave al moverse o al recordarse.
        private readonly Dictionary<int, (int Model, string Key, bool Loose)> _known =
            new Dictionary<int, (int Model, string Key, bool Loose)>();

        public VehicleStorage(ParkedCars parked, Community community, Inventory inventory, Func<int> seed, Func<string> personalId)
        {
            _parked = parked;
            _community = community;
            _inventory = inventory;
            _seed = seed;
            _book = new StashBook(personalId);
        }

        /// <summary>Contenedor de la zona (maletero o interior); nulo si el vehículo no la tiene.</summary>
        public SlotInventory Get(Vehicle vehicle, VehicleZone zone)
        {
            if (zone == VehicleZone.None) return null;
            if (zone != VehicleZone.Trunk && zone != VehicleZone.Engine && !VehicleClassSpace.HasCabin(vehicle.ClassType)) return null;
            string car = KeyFor(vehicle);
            string key = KeyOf(car, zone);
            if (!_book.TryGet(key, out var box))
            {
                UltimoRefugio.Diagnostics.Breadcrumb.Step("coche: generar contenido " + key);
                _book.Add(key, box = Generate(vehicle, zone, car));
            }
            // Conserva la habilidad de saqueador: un material extra la primera vez que se registra en la sesión.
            if (_book.Visit(key) && _rewarded.Add(car) && _community.Has(Skill.Saqueador)) _inventory.Materials += 1;
            return box;
        }

        /// <summary>Ya registrado: se vuelve a abrir sin buscar.</summary>
        public bool Visited(Vehicle vehicle, VehicleZone zone) => _book.Seen(KeyOf(KeyFor(vehicle), zone));

        /// <summary>Marca como cambiado el contenedor para que se guarde.</summary>
        public void MarkModified(Vehicle vehicle, VehicleZone zone) => _book.MarkModified(KeyOf(KeyFor(vehicle), zone));

        /// <summary>Un coche que acaba de recibir id: lo que se guardó por modelo y sitio pasa a su clave nueva.</summary>
        public void Follow(Vehicle vehicle)
        {
            string key = StorageKey.Of(vehicle, _parked), loose = StorageKey.Loose(vehicle);
            if (key != loose) Rename(loose, key);
        }

        public IEnumerable<string> SaveLines
        {
            get
            {
                RefreshKeys();
                return _book.SaveLines();
            }
        }

        /// <summary>Lee los contenedores guardados; las partidas antiguas no tienen ninguno.</summary>
        public void Load(Dictionary<string, string> data)
        {
            _known.Clear();
            _rewarded.Clear();
            _book.Load(data);
        }

        private string KeyFor(Vehicle vehicle)
        {
            string key = StorageKey.Of(vehicle, _parked);
            int model = vehicle.Model.Hash;
            if (_known.TryGetValue(vehicle.Handle, out var old) && old.Model == model && old.Loose && old.Key != key)
                Rename(old.Key, key);
            _known[vehicle.Handle] = (model, key, _parked.IdOf(vehicle) == null);
            return key;
        }

        // El contenido sigue al coche: sin esto se volvería a generar en la clave nueva.
        private void Rename(string from, string to)
        {
            foreach (var zone in Compartments) _book.Move(KeyOf(from, zone), KeyOf(to, zone));
        }

        private void RefreshKeys()
        {
            foreach (int handle in _known.Keys.ToList())
            {
                var vehicle = Entity.FromHandle(handle) as Vehicle;
                if (vehicle == null || !vehicle.Exists()) _known.Remove(handle);
                else KeyFor(vehicle);
            }
        }

        // Los sufijos T y C son los de las partidas antiguas: no cambiarlos.
        private static string KeyOf(string car, VehicleZone zone) => car + ":" + Suffix(zone);

        private static string Suffix(VehicleZone zone)
        {
            switch (zone)
            {
                case VehicleZone.Trunk: return "T";
                case VehicleZone.Glovebox: return "G";
                case VehicleZone.RearSeats: return "R";
                case VehicleZone.Engine: return "M";
                default: return "C";
            }
        }

        private SlotInventory Generate(Vehicle vehicle, VehicleZone zone, string car)
        {
            var (slots, kg) = zone == VehicleZone.Trunk ? VehicleClassSpace.Trunk(vehicle.ClassType)
                : zone == VehicleZone.Glovebox ? (VehicleClassSpace.GloveSlots, VehicleClassSpace.GloveKg)
                : zone == VehicleZone.Engine ? (VehicleClassSpace.EngineSlots, VehicleClassSpace.EngineKg)
                : (VehicleClassSpace.CabinSlots, VehicleClassSpace.CabinKg);
            var box = new SlotInventory(slots, kg);
            var random = new Random(_seed() ^ (int)StorageKey.Fnv1a(car) ^ (int)zone);
            VehicleLoot.Fill(box, zone, VehicleLootPlace.Of(vehicle), random);
            return box;
        }
    }
}
