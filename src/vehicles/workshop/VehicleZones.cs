using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Vehicles
{
    /// <summary>
    /// Dice junto a qué parte de un vehículo está el jugador a pie: motor, maletero o interior. Mide con las dimensiones
    /// del modelo y con la posición de los huesos <c>engine</c>, <c>boot</c> y las puertas delanteras, que se leen una vez
    /// por vehículo y se guardan en coordenadas locales.
    /// </summary>
    internal sealed class VehicleZones
    {
        private const float EngineReach = 1.8f, BikeReach = 1.5f, CabinReach = 1.6f, GoodEngine = 900f;

        private sealed class Shape
        {
            public float HalfLength, HalfWidth, Sign = 1f;
            public Vector3 Engine, Boot, DriverDoor, PassengerDoor;
            public Vector3? RearDriver, RearPassenger;
        }

        private readonly Dictionary<int, Shape> _shapes = new Dictionary<int, Shape>();

        /// <summary>Zona en la que está el jugador y el punto sobre el que mirar o avisar (nulo si no hay zona).</summary>
        public (VehicleZone Zone, Vector3 Anchor) Classify(Vehicle vehicle, Vector3 player)
        {
            var shape = ShapeOf(vehicle);
            var local = vehicle.GetPositionOffset(player);
            float along = local.Y * shape.Sign;
            bool bike = vehicle.Model.IsBike || vehicle.Model.IsBicycle;
            float edge = shape.HalfLength * 0.6f;

            bool engine = bike ? Near(vehicle, shape.Engine, player, BikeReach)
                : along > edge && Math.Abs(local.X) < shape.HalfWidth + 0.5f
                    && Near(vehicle, new Vector3(0f, shape.Sign * (shape.HalfLength + 0.5f), 0f), player, EngineReach);
            bool trunk = bike ? Near(vehicle, new Vector3(0f, -shape.Sign * shape.HalfLength, 0f), player, BikeReach)
                : along < -edge && Math.Abs(local.X) < shape.HalfWidth + 0.5f
                    && Near(vehicle, new Vector3(0f, -shape.Sign * (shape.HalfLength + 0.5f), 0f), player, EngineReach);
            if (engine && trunk) { if (vehicle.EngineHealth < GoodEngine) trunk = false; else engine = false; }
            if (engine) return (VehicleZone.Engine, vehicle.GetOffsetPosition(shape.Engine));
            if (trunk) return (VehicleZone.Trunk, vehicle.GetOffsetPosition(shape.Boot) + new Vector3(0f, 0f, 0.4f));
            if (bike || Math.Abs(local.Y) >= shape.HalfLength * 0.6f || Math.Abs(local.X) < shape.HalfWidth * 0.5f)
                return (VehicleZone.None, Vector3.Zero);
            bool driver = local.X < 0f;
            var door = driver ? shape.DriverDoor : shape.PassengerDoor;
            var rear = driver ? shape.RearDriver : shape.RearPassenger;
            // Puerta delantera del conductor: asientos; la del acompañante: guantera; la trasera, si la hay: asientos de atrás.
            var zone = driver ? VehicleZone.Cabin : VehicleZone.Glovebox;
            if (rear.HasValue && vehicle.GetOffsetPosition(rear.Value).DistanceTo2D(player) < vehicle.GetOffsetPosition(door).DistanceTo2D(player))
            {
                door = rear.Value;
                zone = VehicleZone.RearSeats;
            }
            return Near(vehicle, door, player, CabinReach)
                ? (zone, vehicle.GetOffsetPosition(door) + new Vector3(0f, 0f, 0.3f))
                : (VehicleZone.None, Vector3.Zero);
        }

        /// <summary>Dónde está el motor ahora (para colgar el panel).</summary>
        public Vector3 EnginePoint(Vehicle vehicle) => vehicle.GetOffsetPosition(ShapeOf(vehicle).Engine);

        /// <summary>Lado del vehículo donde va el capó: positivo si el motor está delante; para elegir capó (4) o maletero (5).</summary>
        public float EngineSign(Vehicle vehicle) => ShapeOf(vehicle).Sign;

        private static bool Near(Vehicle vehicle, Vector3 localPoint, Vector3 player, float reach) =>
            vehicle.GetOffsetPosition(localPoint).DistanceTo2D(player) < reach;

        private Shape ShapeOf(Vehicle vehicle)
        {
            if (_shapes.TryGetValue(vehicle.Handle, out var known)) return known;
            if (_shapes.Count > 64) _shapes.Clear();
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, vehicle.Model.Hash, min, max);
            var low = min.GetResult<Vector3>();
            var high = max.GetResult<Vector3>();
            var shape = new Shape { HalfLength = (high.Y - low.Y) / 2f, HalfWidth = (high.X - low.X) / 2f };
            int engine = Bone(vehicle, "engine");
            shape.Sign = engine >= 0 && vehicle.GetPositionOffset(BonePosition(vehicle, engine)).Y < 0f ? -1f : 1f;
            shape.Engine = engine >= 0 ? vehicle.GetPositionOffset(BonePosition(vehicle, engine))
                : new Vector3(0f, shape.HalfLength * 0.7f, 0.5f);
            shape.Boot = LocalBone(vehicle, "boot", new Vector3(0f, -shape.Sign * shape.HalfLength, 0.5f));
            shape.DriverDoor = LocalBone(vehicle, "door_dside_f", new Vector3(-shape.HalfWidth, 0f, 0.6f));
            shape.PassengerDoor = LocalBone(vehicle, "door_pside_f", new Vector3(shape.HalfWidth, 0f, 0.6f));
            if (Bone(vehicle, "door_dside_r") >= 0) shape.RearDriver = LocalBone(vehicle, "door_dside_r", Vector3.Zero);
            if (Bone(vehicle, "door_pside_r") >= 0) shape.RearPassenger = LocalBone(vehicle, "door_pside_r", Vector3.Zero);
            _shapes[vehicle.Handle] = shape;
            return shape;
        }

        private static int Bone(Vehicle vehicle, string name) =>
            Function.Call<int>(Hash.GET_ENTITY_BONE_INDEX_BY_NAME, vehicle, name);

        private static Vector3 BonePosition(Vehicle vehicle, int bone) =>
            Function.Call<Vector3>(Hash.GET_WORLD_POSITION_OF_ENTITY_BONE, vehicle, bone);

        private static Vector3 LocalBone(Vehicle vehicle, string name, Vector3 fallback)
        {
            int bone = Bone(vehicle, name);
            return bone >= 0 ? vehicle.GetPositionOffset(BonePosition(vehicle, bone)) : fallback;
        }
    }
}
