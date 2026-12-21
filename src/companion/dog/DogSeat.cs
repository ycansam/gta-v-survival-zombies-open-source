using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Companion
{
    /// <summary>Dónde y cómo viaja el perro en un vehículo concreto.</summary>
    internal sealed class DogSeatPlan
    {
        public Vehicle Vehicle;
        public int SeatBone, DoorBone, Door;
        public string Dict;
        /// <summary>+1 puerta a la derecha del vehículo, -1 a la izquierda.</summary>
        public float Side;
        /// <summary>Desplazamiento local respecto del hueso del asiento (o del vehículo si no hay hueso).</summary>
        public Vector3 Offset;
    }

    /// <summary>Elige vehículo apto, asiento libre, puerta y diccionario de animaciones.</summary>
    internal static class DogSeat
    {
        private const string DictBase = "creatures@rottweiler@in_vehicle@";
        // Asiento, hueso del asiento, hueso de la puerta, puerta (0 delantera izq., 1 delantera der., 2 trasera izq., 3 trasera der.).
        private static readonly (VehicleSeat Seat, string SeatBone, string DoorBone, int Door)[] Candidates =
        {
            (VehicleSeat.Passenger, "seat_pside_f", "door_pside_f", 1),
            (VehicleSeat.RightRear, "seat_pside_r", "door_pside_r", 3),
            (VehicleSeat.LeftRear, "seat_dside_r", "door_dside_r", 2)
        };

        /// <summary>Null si el vehículo no admite al perro (se queda oculto).</summary>
        public static DogSeatPlan Plan(Vehicle v)
        {
            if (v == null || !v.Exists() || v.IsDead || v.PassengerCapacity < 1) return null;
            string suffix = Suffix(v.ClassType);
            if (suffix == null) return null;
            foreach (var c in Candidates)
            {
                if (!v.IsSeatFree(c.Seat)) continue;
                int seatBone = Bone(v, c.SeatBone);
                int doorBone = Bone(v, c.DoorBone), door = c.Door;
                // Coche de dos puertas: sin puerta trasera usa la del copiloto.
                if (doorBone < 0) { doorBone = Bone(v, "door_pside_f"); door = 1; }
                float side = c.Seat == VehicleSeat.LeftRear ? -1f : 1f;
                if (seatBone >= 0 || doorBone >= 0)
                    side = Local(v, World(v, doorBone >= 0 ? doorBone : seatBone)).X >= 0f ? 1f : -1f;
                // Sin hueso de asiento: posición calculada con las dimensiones del vehículo (estimada).
                var offset = seatBone >= 0 ? SeatOffset + new Vector3(0f, 0f, ZAdjust(suffix)) : Calculated(v, side);
                return new DogSeatPlan { Vehicle = v, SeatBone = seatBone, DoorBone = doorBone, Door = doorBone >= 0 ? door : -1, Dict = DictBase + suffix, Side = side, Offset = offset };
            }
            return null;
        }

        // Estimado: el perro se apoya sobre el plano del asiento, algo adelantado.
        private static readonly Vector3 SeatOffset = new Vector3(0f, 0.1f, 0.35f);

        /// <summary>Ajuste de altura por tipo de coche (estimado): bajo el techo de deportivos, algo más alto en 4x4 y furgonetas.</summary>
        private static float ZAdjust(string suffix) => suffix == "low_car" ? -0.08f : suffix == "4x4" || suffix == "van" ? 0.05f : 0f;

        private static Vector3 Calculated(Vehicle v, float side)
        {
            var outMin = new OutputArgument();
            var outMax = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, v.Model.Hash, outMin, outMax);
            Vector3 min = outMin.GetResult<Vector3>(), max = outMax.GetResult<Vector3>();
            return new Vector3(side * 0.3f, min.Y + (max.Y - min.Y) * 0.3f, min.Z + (max.Z - min.Z) * 0.35f);
        }

        /// <summary>Punto de referencia de la puerta (hueso de puerta, de asiento o, sin ninguno, el lado del vehículo).</summary>
        public static Vector3 BonePosition(DogSeatPlan p) =>
            p.DoorBone >= 0 ? World(p.Vehicle, p.DoorBone) : p.SeatBone >= 0 ? World(p.Vehicle, p.SeatBone)
            : Function.Call<Vector3>(Hash.GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS, p.Vehicle, p.Side * 1.0f, 0f, 0f);

        /// <summary>Punto en el suelo, fuera de la puerta.</summary>
        public static Vector3 DoorPoint(DogSeatPlan p)
        {
            var bone = BonePosition(p);
            var point = bone + p.Vehicle.RightVector * (p.Side * 1.0f);
            float ground = GTA.World.GetGroundHeight(point);
            point.Z = ground > 0f ? ground : bone.Z - 0.6f;
            return point;
        }

        /// <summary>Hueco en el suelo junto a la puerta, para dejarlo al bajar.</summary>
        public static Vector3 ExitPoint(DogSeatPlan p)
        {
            var bone = BonePosition(p);
            var local = Local(p.Vehicle, bone);
            return Function.Call<Vector3>(Hash.GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS, p.Vehicle, p.Side * 2.0f, local.Y, 0f);
        }

        private static string Suffix(VehicleClass c)
        {
            switch (c)
            {
                case VehicleClass.Motorcycles: case VehicleClass.Cycles: case VehicleClass.Boats:
                case VehicleClass.Helicopters: case VehicleClass.Planes: case VehicleClass.Trains: return null;
                case VehicleClass.SUVs: case VehicleClass.OffRoad: case VehicleClass.Industrial:
                case VehicleClass.Utility: case VehicleClass.Military: return "4x4";
                case VehicleClass.Sports: case VehicleClass.Super: case VehicleClass.Coupes: case VehicleClass.Muscle:
                case VehicleClass.SportsClassics: case VehicleClass.Compacts: return "low_car";
                case VehicleClass.Vans: case VehicleClass.Commercial: case VehicleClass.Service:
                case VehicleClass.Emergency: return "van";
                default: return "std_car";
            }
        }

        private static int Bone(Vehicle v, string name) => Function.Call<int>(Hash.GET_ENTITY_BONE_INDEX_BY_NAME, v, name);

        private static Vector3 World(Vehicle v, int bone) => Function.Call<Vector3>(Hash.GET_WORLD_POSITION_OF_ENTITY_BONE, v, bone);

        private static Vector3 Local(Vehicle v, Vector3 world) =>
            Function.Call<Vector3>(Hash.GET_OFFSET_FROM_ENTITY_GIVEN_WORLD_COORDS, v, world.X, world.Y, world.Z);
    }
}
