using System;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Memory
{
    /// <summary>Deja un coche abandonado como se lo dejó el desastre.</summary>
    internal static class Wreck
    {
        /// <summary>Moto abandonada: motor y depósito rotos, ruedas reventadas y a veces caída de lado.</summary>
        public static void BreakBike(Vehicle vehicle, Random random, int fallenPercent)
        {
            vehicle.DirtLevel = 12f;
            // Estable: motor y depósito por encima de los umbrales de fuego y explosión (≤0 / <0 hacen arder la moto).
            vehicle.EngineHealth = 100f + random.Next(0, 150);
            vehicle.PetrolTankHealth = 600f + random.Next(0, 300);
            Function.Call(Hash.SET_VEHICLE_ENGINE_ON, vehicle, false, true, true);
            vehicle.BodyHealth = 150f + random.Next(0, 500);
            vehicle.IsDriveable = false;
            foreach (int tyre in new[] { 0, 4 })
                if (random.Next(100) < 65) Function.Call(Hash.SET_VEHICLE_TYRE_BURST, vehicle, tyre, true, 1000f);
            for (int i = random.Next(1, 3); i > 0; i--)
                Function.Call(Hash.SET_VEHICLE_DAMAGE, vehicle, (float)(random.NextDouble() - 0.5),
                    (float)(random.NextDouble() * 2 - 1), 0.2f, 500f, 500f, true);
            if (random.Next(100) < fallenPercent)
            {
                var rotation = vehicle.Rotation;
                vehicle.Rotation = new GTA.Math.Vector3(rotation.X, random.Next(2) == 0 ? 80f : -80f, rotation.Z);
                vehicle.Position += new GTA.Math.Vector3(0f, 0f, 0.25f);
            }
        }

        /// <summary>Vehículo casi sano: algo de polvo y un rasguño, sigue arrancando.</summary>
        public static void Scuff(Vehicle vehicle, Random random)
        {
            vehicle.DirtLevel = 3f + random.Next(0, 5);
            vehicle.BodyHealth = 850f + random.Next(0, 150);
            vehicle.EngineHealth = 900f + random.Next(0, 100);
        }

        public static void Break(Vehicle vehicle, Random random)
        {
            vehicle.DirtLevel = 14f;
            vehicle.EngineHealth = 0f;
            vehicle.BodyHealth = 200f + random.Next(0, 400);
            vehicle.IsDriveable = false;
            for (int window = 0; window < 4; window++)
                if (random.Next(100) < 45) Function.Call(Hash.SMASH_VEHICLE_WINDOW, vehicle, window);
            foreach (int tyre in new[] { 0, 1, 4, 5 })
                if (random.Next(100) < 35) Function.Call(Hash.SET_VEHICLE_TYRE_BURST, vehicle, tyre, true, 1000f);
            if (random.Next(100) < 30) Function.Call(Hash.SET_VEHICLE_DOOR_BROKEN, vehicle, random.Next(0, 2), false);
            if (random.Next(100) < 30) Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, vehicle, 4, false, true);
            // Golpes de choque repartidos por la carrocería.
            for (int i = random.Next(1, 4); i > 0; i--)
                Function.Call(Hash.SET_VEHICLE_DAMAGE, vehicle, (float)(random.NextDouble() * 2 - 1),
                    (float)(random.NextDouble() * 4 - 2), 0.3f, 600f, 600f, true);
        }
    }
}
