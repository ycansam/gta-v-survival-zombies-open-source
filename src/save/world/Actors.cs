using GTA;
using GTA.Math;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Saves.Roster
{
    /// <summary>Copia personajes y vehículos del mundo a la partida y los vuelve a crear en su sitio.</summary>
    internal static class Actors
    {
        // La posición de un personaje es la de su centro; al crearlo se pide la del suelo.
        private const float Waist = 1f;

        public static ActorRecord Capture(Ped ped) => new ActorRecord
        {
            Model = ped.Model.Hash, X = ped.Position.X, Y = ped.Position.Y, Z = ped.Position.Z, Heading = ped.Heading,
            Health = ped.Health, MaxHealth = ped.MaxHealth, Armor = ped.Armor, Weapon = (uint)ped.Weapons.Current.Hash,
            Accuracy = ped.Accuracy,
        };

        public static VehicleRecord Capture(Vehicle car) => new VehicleRecord
        {
            Model = car.Model.Hash, X = car.Position.X, Y = car.Position.Y, Z = car.Position.Z, Heading = car.Heading,
            Engine = car.EngineHealth, Body = car.BodyHealth,
        };

        public static Vector3 At(ActorRecord r) => new Vector3(r.X, r.Y, r.Z);

        /// <summary>Nulo si el modelo aún no carga o no queda sitio.</summary>
        public static Ped Create(ActorRecord r)
        {
            var model = new Model(r.Model);
            if (!Pools.PedRoom || !model.IsValid || !model.Request(500)) return null;
            var ped = World.CreatePed(model, new Vector3(r.X, r.Y, r.Z - Waist));
            model.MarkAsNoLongerNeeded();
            if (ped == null) return null;
            Pools.AddPed();
            ped.IsPersistent = true;
            ped.Heading = r.Heading;
            Restore(ped, r);
            return ped;
        }

        /// <summary>Vida y armadura guardadas, sobre un personaje ya armado por su dueño.</summary>
        public static void Restore(Ped ped, ActorRecord r)
        {
            if (r.MaxHealth > 0) ped.MaxHealth = r.MaxHealth;
            if (r.Health > 0) ped.Health = r.Health;
            ped.Armor = r.Armor;
        }

        public static Vehicle Create(VehicleRecord r)
        {
            var model = new Model(r.Model);
            if (!Pools.VehicleRoom || !model.IsValid || !model.Request(500)) return null;
            var car = World.CreateVehicle(model, new Vector3(r.X, r.Y, r.Z), r.Heading);
            model.MarkAsNoLongerNeeded();
            if (car == null || !car.Exists()) return null;
            Pools.AddVehicle();
            car.IsPersistent = true;
            car.PlaceOnGround();
            car.EngineHealth = r.Engine;
            car.BodyHealth = r.Body;
            return car;
        }
    }
}
