using System;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Memory
{
    /// <summary>Lee y devuelve a un vehículo del juego su <see cref="CarState"/>.</summary>
    internal static class CarStateReader
    {
        private const int Windows = 8, Doors = 6, Black = 12;
        private const float OpenRatio = 0.1f;
        private static readonly int[] Tyres = { 0, 1, 2, 3, 4, 5 };

        public static CarState Read(Vehicle vehicle)
        {
            var state = new CarState
            {
                Engine = vehicle.EngineHealth, Body = vehicle.BodyHealth, Tank = vehicle.PetrolTankHealth,
                Dirt = vehicle.DirtLevel, EngineOn = vehicle.IsEngineRunning, Destroyed = vehicle.IsDead,
                Lock = Function.Call<int>(Hash.GET_VEHICLE_DOOR_LOCK_STATUS, vehicle),
            };
            for (int i = 0; i < Windows; i++)
                if (!Function.Call<bool>(Hash.IS_VEHICLE_WINDOW_INTACT, vehicle, i)) state.Windows |= 1 << i;
            for (int i = 0; i < Doors; i++)
            {
                if (!Function.Call<bool>(Hash.GET_IS_DOOR_VALID, vehicle, i)) continue;
                if (Function.Call<bool>(Hash.IS_VEHICLE_DOOR_DAMAGED, vehicle, i)) state.DoorsBroken |= 1 << i;
                else if (Function.Call<float>(Hash.GET_VEHICLE_DOOR_ANGLE_RATIO, vehicle, i) > OpenRatio) state.DoorsOpen |= 1 << i;
            }
            foreach (int tyre in Tyres)
                if (Function.Call<bool>(Hash.IS_VEHICLE_TYRE_BURST, vehicle, tyre, false)) state.Tyres |= 1 << tyre;
            return state;
        }

        public static void Apply(Vehicle vehicle, CarState state)
        {
            vehicle.DirtLevel = state.Dirt;
            // Nunca en negativo: el juego le prendería fuego al cargar.
            vehicle.EngineHealth = Math.Max(0f, state.Engine);
            vehicle.BodyHealth = Math.Max(0f, state.Body);
            vehicle.PetrolTankHealth = Math.Max(650f, state.Tank);
            for (int i = 0; i < Windows; i++)
                if ((state.Windows & 1 << i) != 0) Function.Call(Hash.SMASH_VEHICLE_WINDOW, vehicle, i);
                else Function.Call(Hash.FIX_VEHICLE_WINDOW, vehicle, i);
            for (int i = 0; i < Doors; i++)
                if ((state.DoorsBroken & 1 << i) != 0) Function.Call(Hash.SET_VEHICLE_DOOR_BROKEN, vehicle, i, true);
                else if ((state.DoorsOpen & 1 << i) != 0) Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, vehicle, i, false, true);
            foreach (int tyre in Tyres)
                if ((state.Tyres & 1 << tyre) != 0) Function.Call(Hash.SET_VEHICLE_TYRE_BURST, vehicle, tyre, false, 1000f);
                else Function.Call(Hash.SET_VEHICLE_TYRE_FIXED, vehicle, tyre);
            Function.Call(Hash.SET_VEHICLE_DOORS_LOCKED, vehicle, state.Lock);
            if (state.Destroyed)
            {
                vehicle.IsDriveable = false;
                vehicle.EngineHealth = 0f;
                Function.Call(Hash.SET_VEHICLE_COLOURS, vehicle, Black, Black);
            }
            bool running = state.EngineOn && !state.Destroyed;
            Function.Call(Hash.SET_VEHICLE_KEEP_ENGINE_ON_WHEN_ABANDONED, vehicle, running);
            Function.Call(Hash.SET_VEHICLE_ENGINE_ON, vehicle, running, true, false);
        }
    }
}
