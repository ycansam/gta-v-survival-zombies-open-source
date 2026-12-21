using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Spawning
{
    /// <summary>Utilidades de colocación en el mundo.</summary>
    internal static class Spawn
    {
        private static readonly Random Random = new Random();

        public static int Next(int min, int max) => Random.Next(min, max);

        public static float Range(float min, float max) => min + (float)Random.NextDouble() * (max - min);

        public static Vector3 Around(Vector3 center, float min, float max)
        {
            double angle = Random.NextDouble() * Math.PI * 2;
            float distance = Range(min, max);
            return center + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * distance;
        }

        /// <summary>Falso si el jugador lo vería aparecer: demasiado cerca o a la vista.</summary>
        public static bool Unseen(Vector3 point, Vector3 player, float min, float farEnough)
        {
            float distance = point.DistanceTo(player);
            if (distance < min) return false;
            return distance > farEnough
                || !Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, point.X, point.Y, point.Z + 1f, 3f);
        }

        /// <summary>Cerca y a la vista: crear algo ahí es hacerlo aparecer en la cara del jugador.</summary>
        public static bool InFace(Vector3 point) => !GTA.UI.Screen.IsFadedOut
            && point.DistanceTo(Game.Player.Character.Position) < 90f
            && Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, point.X, point.Y, point.Z + 1f, 3f);

        /// <summary>Punto de calle más cercano y su orientación; falso si no hay nodo cargado.</summary>
        public static bool Road(Vector3 near, out Vector3 position, out float heading)
        {
            var outPosition = new OutputArgument();
            var outHeading = new OutputArgument();
            bool found = Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING,
                near.X, near.Y, near.Z, outPosition, outHeading, 1, 3f, 0);
            position = found ? outPosition.GetResult<Vector3>() : Vector3.Zero;
            heading = found ? outHeading.GetResult<float>() : 0f;
            return found;
        }

        /// <summary>Lleva un punto al suelo; falso si esa zona aún no está cargada.</summary>
        public static bool Ground(Vector3 point, out Vector3 grounded)
        {
            float height = World.GetGroundHeight(point + new Vector3(0f, 0f, 3f));
            if (height == 0f) height = World.GetGroundHeight(point + new Vector3(0f, 0f, 30f));
            grounded = new Vector3(point.X, point.Y, height);
            return height != 0f;
        }

        /// <summary>
        /// Altura del terreno lejano, donde aún no hay colisión cargada: el mapa de alturas del juego. Se toma el punto más bajo de
        /// cinco muestras para que un tejado suelto no suba el árbol; falso si no hay dato.
        /// </summary>
        public static bool FarGround(float x, float y, out Vector3 grounded)
        {
            float low = float.MaxValue;
            foreach (var (dx, dy) in new[] { (0f, 0f), (8f, 0f), (-8f, 0f), (0f, 8f), (0f, -8f) })
            {
                float z = Function.Call<float>((Hash)0x29C24BFBED8AB8FB, x + dx, y + dy) /* GET_HEIGHTMAP_TOP_Z_FOR_POSITION */;
                if (z < -40f || z > 1200f) { grounded = Vector3.Zero; return false; }
                if (z < low) low = z;
            }
            grounded = new Vector3(x, y, low);
            return true;
        }

        /// <summary>Objeto alargado apoyado en el suelo de todo su largo; nulo si no hay suelo o no se puede.</summary>
        public static Prop Standing(string name, Vector3 position, float heading)
        {
            if (position.DistanceTo2D(Game.Player.Character.Position) < 4f) return null;
            if (Scenario.ScenicCars.IsShell(name)) { Scenario.ScenicCars.Offer(position, heading, name); return null; }
            var model = new Model(name);
            if (!model.IsValid || !model.Request(500)) return null;
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, model.Hash, min, max);
            Vector3 low = min.GetResult<Vector3>(), high = max.GetResult<Vector3>();
            bool sideways = high.X - low.X < high.Y - low.Y;
            float half = System.Math.Max(high.X - low.X, high.Y - low.Y) / 2f * 0.9f;
            double angle = (heading + (sideways ? 90f : 0f)) * System.Math.PI / 180.0;
            var along = new Vector3((float)System.Math.Cos(angle), (float)System.Math.Sin(angle), 0f) * half;
            float floor = float.MaxValue;
            foreach (var at in new[] { position, position - along, position + along })
                if (Ground(at, out var ground) && System.Math.Abs(ground.Z - position.Z) < 3f) floor = System.Math.Min(floor, ground.Z);
            if (floor == float.MaxValue) return null;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("crear prop (Spawn.Standing) m=" + model.Hash + " en " + position);
            var prop = World.CreatePropNoOffset(model, new Vector3(position.X, position.Y, floor - low.Z - 0.05f), false);
            model.MarkAsNoLongerNeeded();
            if (prop == null) return null;
            prop.Heading = heading;
            prop.IsPositionFrozen = true;
            Function.Call(Hash.SET_ENTITY_LOD_DIST, prop, 450);
            return prop;
        }

        public static Prop Prop(string name, Vector3 position, float heading)
        {
            // Nada se materializa encima del jugador.
            if (position.DistanceTo2D(Game.Player.Character.Position) < 4f) return null;
            // Las carcasas de coche son coches reales de escenario (ScenicCars), no props.
            if (Scenario.ScenicCars.IsShell(name)) { Scenario.ScenicCars.Offer(position, heading, name); return null; }
            var model = new Model(name);
            if (!model.IsValid || !model.Request(500)) return null;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("crear prop (Spawn.Prop) " + name + " en " + position);
            var prop = World.CreateProp(model, position, false, true);
            model.MarkAsNoLongerNeeded();
            if (prop == null) return null;
            prop.Heading = heading;
            prop.IsPositionFrozen = true;
            Function.Call(Hash.SET_ENTITY_LOD_DIST, prop, 450);
            PropKeeper.Watch(prop, name);
            return prop;
        }
    }
}
