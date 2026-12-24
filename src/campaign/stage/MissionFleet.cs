using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>Un solo ejemplar de cada vehículo del reparto, apuntado en los coches recordados, y su icono en el mapa.</summary>
    internal sealed class MissionFleet
    {
        private readonly ParkedCars _cars;
        private readonly Dictionary<string, Blip> _blips = new Dictionary<string, Blip>();

        public MissionFleet(ParkedCars cars) => _cars = cars;

        /// <summary>Cada fotograma sin entidad (o con ella destrozada): falso si hay que crearlo.</summary>
        public bool Find(CastEntry entry)
        {
            string id = MissionRides.Id(entry.Id);
            bool kept = MissionRides.Of(entry.Id) != null;
            var live = _cars.Live(id);
            var record = _cars.Record(id);
            bool destroyed = live != null && live.IsDead;
            var choice = MissionRides.Choose(kept, live != null, destroyed, record != null);
            if (choice == RideChoice.Use) { Take(entry, live); return true; }
            if (choice == RideChoice.Wait)
            {
                entry.Position = record.Position;
                entry.Heading = record.Heading;
                return true;
            }
            if (record != null || live != null) _cars.Discard(id);
            if (destroyed)
            {
                entry.Entity = null;
                entry.Position = entry.Home;
            }
            return false;
        }

        public void Created(CastEntry entry) => _cars.Bind(MissionRides.Id(entry.Id), (Vehicle)entry.Entity);

        private static void Take(CastEntry entry, Vehicle vehicle)
        {
            vehicle.IsPersistent = true;
            MissionVehicle.Protect(vehicle);
            MissionVehicle.Heal(vehicle);
            entry.Entity = vehicle;
            entry.DriveDirty = true;
        }

        /// <summary>El guion deja de usarlo: el que el jugador ha movido sigue donde está; los demás se retiran.</summary>
        public void Drop(CastEntry entry)
        {
            Unmark(entry.Id);
            string id = MissionRides.Id(entry.Id);
            if (MissionRides.Of(entry.Id) != null && _cars.Record(id) != null) return;
            if (entry.Exists && entry.Entity == Game.Player.Character.CurrentVehicle) { entry.Entity.MarkAsNoLongerNeeded(); return; }
            if (entry.Exists) entry.Entity.Delete();
            _cars.Discard(id);
        }

        /// <summary>Lo lleva a otro sitio (viaje saltado o reaparición al volante).</summary>
        public void Bring(CastEntry entry, Vector3 at, float heading)
        {
            entry.Position = at;
            entry.Heading = heading;
            if (entry.Exists)
            {
                entry.Entity.Position = at + new Vector3(0f, 0f, 0.5f);
                entry.Entity.Heading = heading;
                ((Vehicle)entry.Entity).PlaceOnGround();
            }
            _cars.Move(MissionRides.Id(entry.Id), at, heading);
        }

        /// <summary>Campaña reiniciada: se vuelven a crear donde diga el guion.</summary>
        public void Forget()
        {
            var ride = Game.Player.Character.CurrentVehicle;
            foreach (var keeper in MissionRides.Kept)
            {
                string id = MissionRides.Id(keeper.Cast);
                var live = _cars.Live(id);
                if (live != null && live == ride) continue;
                live?.Delete();
                _cars.Discard(id);
            }
        }

        public void Show(CastEntry entry, Ped player)
        {
            var keeper = MissionRides.Of(entry.Id);
            if (keeper == null) return;
            if (entry.Exists && player.CurrentVehicle == entry.Entity) { Unmark(entry.Id); return; }
            if (_blips.TryGetValue(entry.Id, out var blip) && blip.Exists()) { blip.Position = entry.Where; return; }
            blip = World.CreateBlip(entry.Where);
            blip.Sprite = BlipSprite.PersonalVehicleCar;
            blip.Color = BlipColor.Yellow;
            blip.IsShortRange = false;
            blip.Name = keeper.Name;
            _blips[entry.Id] = blip;
        }

        private void Unmark(string id)
        {
            if (_blips.TryGetValue(id, out var blip) && blip.Exists()) blip.Delete();
            _blips.Remove(id);
        }
    }
}
