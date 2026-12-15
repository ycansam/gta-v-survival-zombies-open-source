using System;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Memory
{
    /// <summary>Deja un coche abandonado como se lo dejó el desastre.</summary>
    internal static class Wreck
    {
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
