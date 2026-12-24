using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Events.Bandits.Census;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Events.Bandits
{
    /// <summary>
    /// Da cuerpo a un grupo del censo: armas y resistencia según su rareza, y sus vehículos.
    /// Con vehículo, todos van sentados dentro (nunca un coche vacío ni bandidos sueltos al lado).
    /// </summary>
    internal sealed class BanditSpawner
    {
        private readonly Factions _factions;

        public BanditSpawner(Factions factions) => _factions = factions;

        /// <param name="size">Cuántos se crean (puede ser menos de los del grupo si no caben).</param>
        /// <param name="vehicleRoom">Vehículos de bandidos que caben aún.</param>
        public Encounter Create(Ped player, Vector3 road, float heading, BanditGroupEntry entry, int size, int vehicleRoom)
        {
            int cars = Math.Max(0, Math.Min(entry.Cars, vehicleRoom));
            return cars == 0 ? OnFoot(road, entry, size) : Motorised(player, road, heading, entry, size, cars);
        }

        private Encounter OnFoot(Vector3 road, BanditGroupEntry entry, int size)
        {
            var crew = new List<Ped>();
            var leader = Place(road, entry.Rarity, entry.Leader);
            if (leader == null) return null;
            crew.Add(leader);
            var group = Build(crew, null, entry);
            // Emboscada: quietos y esperando; la patrulla la mueve su cerebro.
            if (!entry.Patrol) leader.Task.GuardCurrentPosition();
            for (int i = 1; i < size; i++)
                group.Enqueue(() =>
                {
                    var ped = Place(road, entry.Rarity, false);
                    if (!entry.Patrol) ped?.Task.GuardCurrentPosition();
                    return ped;
                });
            if (BanditSettings.Warnings) UltimoRefugio.Ui.Notices.Warn($"Cuidado: banda armada ({BanditSettings.RarityNames[entry.Rarity]}) cerca.");
            return group;
        }

        private Ped Place(Vector3 around, int rarity, bool leader)
        {
            var point = World.GetSafeCoordForPed(Spawn.Around(around, 1f, 8f), false, 16);
            return point == Vector3.Zero ? null : Bandit(point, rarity, leader);
        }

        private Encounter Motorised(Ped player, Vector3 road, float heading, BanditGroupEntry entry, int size, int carCount)
        {
            int rarity = entry.Rarity;
            var crew = new List<Ped>();
            var cars = new List<Vehicle>();
            var free = new List<KeyValuePair<Vehicle, VehicleSeat>>();
            var back = new Vector3((float)Math.Sin(heading * Math.PI / 180.0), -(float)Math.Cos(heading * Math.PI / 180.0), 0f);
            for (int c = 0; c < carCount && crew.Count < size; c++)
            {
                var car = Car(Pick(BanditSettings.Vehicles[rarity]), road + back * (BanditSettings.ConvoyGap * c), heading);
                if (car == null) continue;
                var driver = Bandit(road, rarity, crew.Count == 0 && entry.Leader);
                if (driver == null) { car.Delete(); continue; }
                driver.SetIntoVehicle(car, VehicleSeat.Driver);
                Pools.AddVehicle();
                cars.Add(car);
                crew.Add(driver);
                for (int seat = 0; seat < car.PassengerCapacity; seat++) free.Add(new KeyValuePair<Vehicle, VehicleSeat>(car, (VehicleSeat)seat));
            }
            if (cars.Count == 0) return null;
            var group = Build(crew, cars, entry);
            // Solo se piden tantos bandidos como asientos hay: todos entran en un vehículo.
            int wanted = Math.Min(size, crew.Count + free.Count) - crew.Count;
            for (int i = 0; i < wanted; i++)
            {
                var slot = free[i];
                group.Enqueue(() =>
                {
                    if (!slot.Key.Exists()) return null;
                    var ped = Bandit(road, rarity, false);
                    if (ped == null) return null;
                    ped.SetIntoVehicle(slot.Key, slot.Value);
                    return ped;
                });
            }
            if (!group.Patrol) Function.Call(Hash.TASK_VEHICLE_CHASE, crew[0], player);
            if (BanditSettings.Warnings) UltimoRefugio.Ui.Notices.Warn(group.Patrol ? $"Se oyen motores: banda armada ({BanditSettings.RarityNames[rarity]}) patrulla la zona."
                : $"¡Bandidos ({BanditSettings.RarityNames[rarity]})! Vienen en coche a por ti.");
            return group;
        }

        private static Encounter Build(List<Ped> crew, List<Vehicle> cars, BanditGroupEntry entry)
        {
            var group = new Encounter(true, crew, cars?[0], BlipColor.Red, "Bandidos (" + BanditSettings.RarityNames[entry.Rarity] + ")")
            {
                Rarity = entry.Rarity,
                Patrol = entry.Patrol,
            };
            if (cars != null) foreach (var car in cars.Skip(1)) group.Vehicles.Add(car);
            return group;
        }

        private Ped Bandit(Vector3 point, int rarity, bool leader)
        {
            if (!Pools.PedRoom) return null;
            string name = leader ? BanditSettings.LeaderModel[rarity] : null;
            var model = new Model(name ?? Pick(BanditSettings.Models[rarity]));
            if (!model.IsValid || !model.Request(500))
            {
                model = new Model(Pick(BanditSettings.Models[0]));
                if (!model.IsValid || !model.Request(500)) return null;
            }
            var ped = World.CreatePed(model, point);
            model.MarkAsNoLongerNeeded();
            if (ped == null) return null;
            ped.IsPersistent = true;
            ped.RelationshipGroup = _factions.Bandits;
            Arsenal.Give(ped, leader ? BanditSettings.LeaderWeapon[rarity] : Pick(BanditSettings.Weapons[rarity]), 250, true);
            ped.MaxHealth += BanditSettings.HealthBonus[rarity];
            ped.Health = ped.MaxHealth;
            ped.Armor = BanditSettings.Armour[rarity];
            Function.Call(Hash.SET_PED_ACCURACY, ped, 20 + BanditSettings.AccuracyBonus[rarity]);
            Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 2, true);
            return ped;
        }

        private static Vehicle Car(string name, Vector3 at, float heading)
        {
            if (!Pools.VehicleRoom || !Enum.TryParse(name, out VehicleHash hash)) return null;
            var model = new Model(hash);
            if (!model.Request(500)) return null;
            var car = World.CreateVehicle(model, at, heading);
            model.MarkAsNoLongerNeeded();
            if (car == null || !car.Exists()) return null;
            car.IsPersistent = true;
            car.PlaceOnGround();
            return car;
        }

        private static T Pick<T>(T[] items) => items[Spawn.Next(0, items.Length)];
    }
}
