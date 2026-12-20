using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    internal enum Mobility { Fixed, Pushable, Moving }

    /// <summary>Distingue lo que un camión puede empujar de lo que no: mapa, cosas ancladas y lo muy grande son fijos.</summary>
    internal static class Classifier
    {
        private const float MaxHeight = 2.6f, MaxSide = 4.5f;
        private const int StubbornMs = 40000;
        private static readonly Dictionary<int, int> Stubborn = new Dictionary<int, int>();

        /// <summary>No ha cedido al empujar: durante un rato se trata como fijo.</summary>
        public static void GiveUp(Entity entity)
        {
            if (entity != null) Stubborn[entity.Handle] = Game.GameTime + StubbornMs;
        }

        /// <summary>Qué es y por qué se trata así: para los logs.</summary>
        public static string Describe(Entity entity)
        {
            if (entity == null) return "mapa (sin entidad)";
            var size = Size(entity);
            string kind = entity is Vehicle vehicle ? "vehículo " + vehicle.ClassType : entity is Ped ? "ped" : "prop";
            var known = Memory.ObjectCatalog.Get(entity.Model.Hash);
            return $"{kind} modelo {entity.Model.Hash} {size.X:0.0}x{size.Y:0.0}x{size.Z:0.0} anclado={Anchored(entity)} catálogo={known?.movil ?? "-"} → {Of(entity)}";
        }

        public static Mobility Of(Entity entity)
        {
            if (entity == null) return Mobility.Fixed;
            if (Stubborn.TryGetValue(entity.Handle, out int until) && until > Game.GameTime) return Mobility.Fixed;
            if (entity is Ped) return Mobility.Fixed;
            var known = Memory.ObjectCatalog.Get(entity.Model.Hash);
            // Lo vivido antes manda: un modelo contra el que se atascaron es fijo aunque parezca pequeño.
            if (known != null && known.movil == "no") return Mobility.Fixed;
            if (entity is Vehicle vehicle) return OfVehicle(vehicle);
            if (Anchored(entity)) return Mobility.Fixed;
            if (known != null && known.movil == "si") return Mobility.Pushable;
            var size = Size(entity);
            return size.Z <= MaxHeight && size.X <= MaxSide && size.Y <= MaxSide ? Mobility.Pushable : Mobility.Fixed;
        }

        private static Mobility OfVehicle(Vehicle vehicle)
        {
            if (vehicle.Speed > 2f) return Mobility.Moving;
            if (Anchored(vehicle)) return Mobility.Fixed;
            switch (vehicle.ClassType)
            {
                case VehicleClass.Industrial:
                case VehicleClass.Utility:
                case VehicleClass.Commercial:
                case VehicleClass.Military:
                case VehicleClass.Boats:
                case VehicleClass.Helicopters:
                case VehicleClass.Planes:
                case VehicleClass.Trains:
                    return Mobility.Fixed;
                default:
                    return Mobility.Pushable;
            }
        }

        // Congelado, sin física o de misión: forma parte del escenario.
        // Lo que congela el propio mod (decorado, coches aparcados) se puede soltar y empujar: no es escenario. Solo es fijo lo estático del mapa.
        private static bool Anchored(Entity entity) =>
            !entity.IsPositionFrozen && Function.Call<bool>(Hash.IS_ENTITY_STATIC, entity);

        private static Vector3 Size(Entity entity)
        {
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, entity.Model.Hash, min, max);
            var d = max.GetResult<Vector3>() - min.GetResult<Vector3>();
            return new Vector3(d.X, d.Y, d.Z);
        }
    }
}
