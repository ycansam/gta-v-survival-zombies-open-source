using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Memory
{
    /// <summary>
    /// La foto de los alrededores: al guardar se apunta cada vehículo cercano, tocado o no (también el que se pisa), y al
    /// cargar se levanta antes de colocar al jugador. El mismo registro impide que su dueño original cree otro.
    /// </summary>
    internal sealed partial class ParkedCars
    {
        private readonly HashSet<string> _photo = new HashSet<string>();

        public string PhotoLine => "cerca=" + string.Join(",", _photo);

        /// <param name="excluded">Lo que ya guarda o repone otro (transportes, grupos, campaña, escaparate).</param>
        /// <returns>Los que acaban de recibir id.</returns>
        public List<Vehicle> Photograph(Ped player, Func<Vehicle, bool> excluded)
        {
            var added = new List<Vehicle>();
            var ride = player.CurrentVehicle;
            var near = World.GetNearbyVehicles(player.Position, SceneRules.PhotoRadius).Where(v => v.Exists() && v != ride
                && v.Model.IsVehicle && !(v.Driver is Ped driver && driver.Exists() && !driver.IsDead) && !excluded(v));
            foreach (var vehicle in SceneRules.Nearest(near, v => v.Position.DistanceTo(player.Position), SceneRules.PhotoCap, SceneRules.PhotoRadius))
            {
                string id = IdOf(vehicle);
                if (id == null)
                {
                    id = UltimoRefugio.Saves.PersistentId.New('f');
                    _live[id] = vehicle;
                    _rest[id] = vehicle.Position;
                    vehicle.IsPersistent = true;
                    added.Add(vehicle);
                }
                if (!_records.ContainsKey(id)) _photo.Add(id);
                Remember(id, vehicle);
            }
            return added;
        }

        /// <summary>Crea ya, quietos y en su postura, los recordados alrededor de un punto.</summary>
        public void Raise(Vector3 around, string createdElsewhere)
        {
            var near = _records.Values.Where(r => r.Id != createdElsewhere && Live(r.Id) == null).ToList();
            foreach (var record in SceneRules.Nearest(near, r => r.Position.DistanceTo(around), int.MaxValue, SceneRules.RaiseRadius))
                if (!TryPark(record.Id, record.Model, record.Position, record.Heading, true))
                    Diagnostics.StuckLog.Trace($"coche sin reponer {record.Id} en ({record.Position.X:0},{record.Position.Y:0},{record.Position.Z:0})");
        }

        private static CarLook LookOf(Vehicle vehicle)
        {
            var primary = new OutputArgument();
            var secondary = new OutputArgument();
            Function.Call(Hash.GET_VEHICLE_COLOURS, vehicle, primary, secondary);
            var rotation = vehicle.Rotation;
            return new CarLook
            {
                Pitch = rotation.X, Roll = rotation.Y,
                Primary = primary.GetResult<int>(), Secondary = secondary.GetResult<int>(),
            };
        }

        private static void Pose(Vehicle vehicle, CarRecord record)
        {
            if (!(CarLook.Read(record.Look) is CarLook look)) return;
            Function.Call(Hash.SET_VEHICLE_COLOURS, vehicle, look.Primary, look.Secondary);
            if (!SceneRules.Tilted(look.Pitch, look.Roll)) return;
            vehicle.PositionNoOffset = record.Position;
            vehicle.Rotation = new Vector3(look.Pitch, look.Roll, record.Heading);
        }
    }
}
