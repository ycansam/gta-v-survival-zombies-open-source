using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Memory;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Decor
{
    /// <summary>Crea de a un objeto del decorado sin bloquear: si algo no está listo, pide reintentar.</summary>
    internal sealed class PropPlacer
    {
        private readonly DecorModels _models;
        private readonly Layout _layout;

        public PropPlacer(DecorModels models, Layout layout)
        {
            _models = models;
            _layout = layout;
        }

        /// <summary>Nulo sin reintento: descartado. Nulo con retry: probar más tarde (suelo sin cargar, modelo pendiente, jugador cerca).</summary>
        public Prop TryCreate(DecorSpot spot, out bool retry, out bool mobile, out Settling settling)
        {
            retry = false;
            mobile = false;
            settling = null;
            string name = _models.Pick(spot.Kind, spot.Pick, spot.LowOnly, spot.MaxSide, spot.MinHeight, spot.Prefix, spot.Meadow);
            if (name == null) return null;
            bool known = !float.IsNaN(spot.RoadZ);
            bool ok = Spawn.Ground(new Vector3(spot.X, spot.Y, known ? spot.RoadZ : 30f), out var g);
            if (!ok && !known) ok = Spawn.Ground(new Vector3(spot.X, spot.Y, 100f), out g);
            if (!ok)
            {
                retry = true;
                return null;
            }
            if (known && System.Math.Abs(g.Z - spot.RoadZ) > (ParkZones.Contains(spot.X, spot.Y) ? 8f : 3f)) return Discard(spot);
            var height = new OutputArgument();
            if (Function.Call<bool>(Hash.GET_WATER_HEIGHT_NO_WAVES, g.X, g.Y, g.Z + 2f, height) && height.GetResult<float>() > g.Z - 0.3f) return Discard(spot);
            if (!spot.AllowRoad && Function.Call<bool>(Hash.IS_POINT_ON_ROAD, g.X, g.Y, g.Z, 0)) return null;
            if (Spawn.InFace(g) || g.DistanceTo(Game.Player.Character.Position) < 8f || _layout.Avoid != null && _layout.Avoid(g))
            {
                retry = true;
                return null;
            }
            var model = new Model(name);
            if (!model.IsLoaded)
            {
                model.Request();
                retry = true;
                return null;
            }
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, model.Hash, min, max);
            float minZ = min.GetResult<Vector3>().Z;
            bool far = g.DistanceTo(Game.Player.Character.Position) > FarFrom;
            var prop = World.CreatePropNoOffset(model, far ? new Vector3(g.X, g.Y, SettleQueue.SunkZ(g.Z, minZ)) : g - new Vector3(0f, 0f, minZ), false);
            model.MarkAsNoLongerNeeded();
            if (prop == null) return null;
            prop.Rotation = new Vector3(spot.Pitch, spot.Roll, spot.Heading);
            // Cerca, toda pieza sin inclinación se apoya en el suelo real al momento; lejos queda hundida y se asienta al acercarse el jugador.
            bool flat = System.Math.Abs(spot.Pitch) < 0.1f && System.Math.Abs(spot.Roll) < 0.1f;
            if (!far && flat) Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, prop);
            mobile = spot.Collide && _models.IsMobile(spot.Kind, name);
            prop.IsPositionFrozen = far || !mobile;
            if (far) settling = new Settling { Mobile = mobile, Flat = flat, MinZ = minZ };
            prop.IsPersistent = true;
            Function.Call(Hash.SET_ENTITY_LOD_DIST, prop, Lod(spot.Kind));
            Function.Call(Hash.SET_ENTITY_COLLISION, prop, spot.Collide, false);
            return prop;
        }

        private const float FarFrom = 90f;

        private static Prop Discard(DecorSpot spot)
        {
            if (spot.Meadow) MeadowStats.Discards++;
            return null;
        }

        private static int Lod(DecorKind kind)
        {
            switch (kind)
            {
                case DecorKind.Grass:
                case DecorKind.Weed: return DecorSettings.LodGrass;
                case DecorKind.Bush:
                case DecorKind.Vine: return DecorSettings.LodBush;
                case DecorKind.Tree: return DecorSettings.LodTree;
                default: return DecorSettings.LodRubble;
            }
        }
    }
}
