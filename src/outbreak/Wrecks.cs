using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Scenario
{
    /// <summary>Vehículos muertos o encendidos que forman los restos.</summary>
    internal static class Wrecks
    {
        private static readonly VehicleHash[] Models =
        {
            VehicleHash.Emperor2, VehicleHash.Sadler, VehicleHash.Ambulance, VehicleHash.Police,
            VehicleHash.Asterope, VehicleHash.Minivan, VehicleHash.Bus, VehicleHash.Mule,
        };

        /// <param name="running">Abandonado con el motor en marcha y las luces puestas: se puede usar.</param>
        public static Vehicle Create(Vector3 position, float heading, Random random, bool running)
        {
            var model = new Model(Models[random.Next(Models.Length)]);
            if (Memory.MovedThings.Claimed(position) || !model.Request(500)) return null;
            var vehicle = World.CreateVehicle(model, position, heading);
            model.MarkAsNoLongerNeeded();
            if (vehicle == null || !vehicle.Exists()) return null;
            vehicle.IsPersistent = true;
            vehicle.PlaceOnGround();
            vehicle.DirtLevel = 15f;
            Function.Call(Hash.SET_ENTITY_LOD_DIST, vehicle, 300);
            Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, vehicle, random.Next(0, 2), false, true);
            if (running)
            {
                Function.Call(Hash.SET_VEHICLE_ENGINE_ON, vehicle, true, true, false);
                Function.Call(Hash.SET_VEHICLE_LIGHTS, vehicle, 2);
                return vehicle;
            }
            vehicle.EngineHealth = 0f;
            Function.Call(Hash.SMASH_VEHICLE_WINDOW, vehicle, random.Next(0, 4));
            Function.Call(Hash.SET_VEHICLE_TYRE_BURST, vehicle, random.Next(0, 2), true, 1000f);
            Function.Call(Hash.SET_VEHICLE_DAMAGE, vehicle, 0f, random.Next(-2, 3), 0.3f, 600f, 500f, true);
            return vehicle;
        }

        /// <summary>El nodo de calle pertenece a una autopista.</summary>
        public static bool OnHighway(Vector3 node)
        {
            var density = new OutputArgument();
            var flags = new OutputArgument();
            bool found = Function.Call<bool>(Hash.GET_VEHICLE_NODE_PROPERTIES, node.X, node.Y, node.Z, density, flags);
            return found && (flags.GetResult<int>() & 64) != 0;
        }
    }
}
