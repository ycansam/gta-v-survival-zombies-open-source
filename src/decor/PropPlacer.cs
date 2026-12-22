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

        /// <summary>
        /// Nulo sin reintento: descartado. Nulo con retry: probar más tarde (suelo sin cargar, modelo pendiente, jugador cerca).
        /// Con wait, la espera no es un fallo (a la vista, demasiado cerca o suelo lejano aún sin cargar): no gasta intentos.
        /// </summary>
        public Prop TryCreate(DecorSpot spot, out bool retry, out bool wait, out bool mobile, out Settling settling)
        {
            retry = false;
            wait = false;
            mobile = false;
            settling = null;
            // Las carcasas del decorado son coches reales de escenario, no props (ScenicCars).
            if (spot.Kind == DecorKind.Wreck)
            {
                var at = new Vector3(spot.X, spot.Y, spot.RoadZ);
                string prefix = spot.Prefix ?? "";
                if (prefix.Contains("bike")) UltimoRefugio.Scenario.ScenicCars.OfferCar(at, spot.Heading, UltimoRefugio.Scenario.ScenicCars.BikeKind, 0, null);
                else UltimoRefugio.Scenario.ScenicCars.Offer(at, spot.Heading, prefix.Contains("bus") ? "prop_rub_buswreck_01" : prefix.Contains("truk") ? "prop_rub_trukwreck_01" : "prop_rub_carwreck_2");
                return null;
            }
            var biome =Biomes.UsesBiome(spot.Kind) ? Biomes.At(spot.X, spot.Y) : Biome.None;
            string name = _models.Pick(spot.Kind, spot.Pick, spot.LowOnly, spot.MaxSide, spot.MinHeight, spot.Prefix, spot.Meadow, biome);
            if (name == null) return null;
            bool known = !float.IsNaN(spot.RoadZ);
            bool ok = Spawn.Ground(new Vector3(spot.X, spot.Y, known ? spot.RoadZ : 30f), out var g);
            if (!ok && !known) ok = Spawn.Ground(new Vector3(spot.X, spot.Y, 100f), out g);
            // Un árbol lejano aún no tiene colisión debajo: se apoya en el mapa de alturas y se corrige al acercarse.
            bool estimated = false;
            if (!ok && UltimoRefugio.Diagnostics.Switches.On("arboles_lejos") && spot.Kind == DecorKind.Tree && new Vector3(spot.X, spot.Y, 0f).DistanceTo2D(Game.Player.Character.Position) > EstimateFrom)
                estimated = ok = Spawn.FarGround(spot.X, spot.Y, out g);
            if (!ok)
            {
                retry = true;
                wait = new Vector3(spot.X, spot.Y, 0f).DistanceTo2D(Game.Player.Character.Position) > GroundFrom;
                return null;
            }
            if (known && System.Math.Abs(g.Z - spot.RoadZ) > (ParkZones.Contains(spot.X, spot.Y) ? 8f : 3f)) return Discard(spot);
            var height = new OutputArgument();
            if (Function.Call<bool>(Hash.GET_WATER_HEIGHT_NO_WAVES, g.X, g.Y, g.Z + 2f, height) && height.GetResult<float>() > g.Z - 0.3f) return Discard(spot);
            if (!spot.AllowRoad && Function.Call<bool>(Hash.IS_POINT_ON_ROAD, g.X, g.Y, g.Z, 0)) return null;
            if (Spawn.InFace(g) || g.DistanceTo(Game.Player.Character.Position) < 8f || _layout.Avoid != null && _layout.Avoid(g))
            {
                retry = true;
                wait = true;
                return null;
            }
            var model = new Model(name);
            if (!model.IsLoaded)
            {
                UltimoRefugio.Diagnostics.Breadcrumb.Step("pedir modelo " + name);
                model.Request();
                retry = true;
                return null;
            }
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, model.Hash, min, max);
            float minZ = min.GetResult<Vector3>().Z;
            var lowCorner = min.GetResult<Vector3>();
            var highCorner = max.GetResult<Vector3>();
            bool soft = GroundFit.Soft(spot.Kind);
            float radius = System.Math.Min(1.5f, System.Math.Max(highCorner.X - lowCorner.X, highCorner.Y - lowCorner.Y) / 2f);
            bool far = g.DistanceTo(Game.Player.Character.Position) > FarFrom;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("crear decorado " + spot.Kind + " " + name + " m=" + model.Hash + " en " + g + (far ? " lejos" : ""));
            var prop = World.CreatePropNoOffset(model, far ? new Vector3(g.X, g.Y, SettleQueue.SunkZ(g.Z, minZ) - (estimated ? 0.5f : 0f)) : g - new Vector3(0f, 0f, minZ), false);
            // Los modelos del decorado se quedan cargados: soltarlos justo tras crear la pieza dejaba al motor con órdenes de dibujo
            // pendientes sobre un recurso ya liberado y cerraba el juego (GTA5.exe+0x13f36b4, 21-22/12; con esto ya no cae).
            // modelos_residentes=0 en interruptores.txt vuelve al comportamiento anterior.
            if (!UltimoRefugio.Diagnostics.Switches.On("modelos_residentes")) model.MarkAsNoLongerNeeded();
            if (prop == null) return null;
            prop.Rotation = new Vector3(spot.Pitch, spot.Roll, spot.Heading);
            // Cerca, toda pieza sin inclinación se apoya en el suelo real al momento; lejos queda hundida y se asienta al acercarse el jugador.
            bool flat = System.Math.Abs(spot.Pitch) < 0.1f && System.Math.Abs(spot.Roll) < 0.1f;
            // La vegetación baja se baja hasta el punto más bajo del terreno que cubre: no flota en las cuestas.
            if (soft) prop.PositionNoOffset = new Vector3(g.X, g.Y, GroundFit.Z(g.X, g.Y, g.Z, spot.Heading, lowCorner, highCorner));
            else if (!far && flat) Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, prop);
            mobile = spot.Collide && _models.IsMobile(spot.Kind, name);
            prop.IsPositionFrozen = far || !mobile;
            if (far || soft) settling = new Settling { Mobile = mobile, Flat = flat, MinZ = minZ, Soft = soft, Radius = radius, Far = far, Heading = spot.Heading, Lo = lowCorner, Hi = highCorner };
            prop.IsPersistent = true;
            if (UltimoRefugio.Diagnostics.Switches.On("lod_largo")) Function.Call(Hash.SET_ENTITY_LOD_DIST, prop, DecorSettings.Lod(spot.Kind));
            Function.Call(Hash.SET_ENTITY_COLLISION, prop, spot.Collide, false);
            return prop;
        }

        // Sin suelo a más de GroundFrom es que la colisión aún no ha cargado: se espera sin gastar intentos.
        private const float FarFrom = 90f, EstimateFrom = 220f, GroundFrom = 120f;

        private static Prop Discard(DecorSpot spot)
        {
            if (spot.Meadow) MeadowStats.Discards++;
            return null;
        }
    }
}
