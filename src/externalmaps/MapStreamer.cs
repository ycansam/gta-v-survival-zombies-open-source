using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.ExternalMaps
{
    /// <summary>
    /// Pone solos, sin menús, los mapas XML de Menyoo de la carpeta <c>mapas</c> del mod: lee uno por cuarto de segundo
    /// y crea solo los objetos cercanos al jugador (con tope), borrando los que quedan lejos. Los props pequeños y medianos
    /// nacen congelados y pasan a dinámicos con el suelo cargado; las estructuras y la vegetación siguen fijas; los props con
    /// forma de coche (y los vehículos del XML) son coches reales de escenario (<see cref="ScenicCars"/>).
    /// </summary>
    internal sealed class MapStreamer
    {
        private const float Show = 150f, Forget = 210f, Cell = 100f, MovedAway = 1.5f, Regrounded = 1f;
        private const int Cap = 450, PerTick = 6, EveryMs = 350, MaxTries = 5;
        private const string IdPrefix = "mapa:";

        private readonly Queue<string> _pending;
        private readonly Dictionary<long, List<MapPlacement>> _grid = new Dictionary<long, List<MapPlacement>>();
        private readonly List<MapPlacement> _live = new List<MapPlacement>();
        private readonly HashSet<string> _carried = new HashSet<string>();
        private readonly string _carriedPath;
        private int _next;

        public MapStreamer(string folder)
        {
            _pending = new Queue<string>(MenyooMapReader.Files(folder));
            _carriedPath = folder.TrimEnd('\\', '/') + "-llevados.txt";
            try { if (File.Exists(_carriedPath)) foreach (var line in File.ReadAllLines(_carriedPath)) _carried.Add(line.Trim()); }
            catch (Exception) { /* sin el archivo, los coches llevados reaparecen en su sitio */ }
            ScenicCars.Taken += OnCarTaken;
        }

        /// <summary>Recibe un prop que el jugador ha movido y su id estable; lo recuerda donde quedó (MovedProps).</summary>
        public Func<Prop, string, bool> Adopt { get; set; }

        /// <summary>Dice si la colocación original ya fue movida y vive en otro sitio.</summary>
        public Func<string, bool> Taken { get; set; }

        public int Placements { get; private set; }
        public int Alive => _live.Count;

        public void Update(Ped player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + EveryMs;
            LoadNext();
            Release(player.Position);
            Settle();
            Create(player.Position);
        }

        public void Clear()
        {
            foreach (var placement in _live) Delete(placement);
            _live.Clear();
            ScenicCars.Taken -= OnCarTaken;
        }

        private void LoadNext()
        {
            if (_pending.Count == 0) return;
            try
            {
                foreach (var placement in MenyooMapReader.Read(_pending.Dequeue()))
                {
                    long key = KeyOf(placement.Position.X, placement.Position.Y);
                    if (!_grid.TryGetValue(key, out var cell)) _grid[key] = cell = new List<MapPlacement>();
                    cell.Add(placement);
                    Placements++;
                }
            }
            catch (Exception) { /* un mapa roto no debe tirar el mod: se salta */ }
        }

        private void Release(Vector3 player)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var placement = _live[i];
                if (placement.Live && placement.Position.DistanceTo2D(player) < Forget) continue;
                Delete(placement);
                _live.RemoveAt(i);
            }
        }

        // Los movibles se sueltan con el suelo cargado; si alguien los aparta de su sitio, pasan a MovedProps y el original no vuelve.
        private void Settle()
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var placement = _live[i];
                if (!placement.Movable || !placement.Live) continue;
                var prop = placement.Prop;
                if (!placement.Settled)
                {
                    Function.Call(Hash.REQUEST_COLLISION_AT_COORD, placement.Position.X, placement.Position.Y, placement.Position.Z);
                    if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, prop)) continue;
                    // Solo se apoya en el suelo si está pegado a él: lo que reposa sobre una mesa o estantería se queda donde el autor lo puso.
                    if (UltimoRefugio.Spawning.Spawn.Ground(prop.Position, out var ground) && Math.Abs(prop.Position.Z - ground.Z) < Regrounded)
                        Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, prop);
                    Function.Call(Hash.SET_ENTITY_COLLISION, prop, true, true);
                    Function.Call(Hash.SET_ENTITY_DYNAMIC, prop, true);
                    prop.IsPositionFrozen = false;
                    Function.Call(Hash.ACTIVATE_PHYSICS, prop);
                    placement.Settled = true;
                    continue;
                }
                if (prop.Position.DistanceTo(placement.Position) <= MovedAway || Adopt == null || !Adopt(prop, IdPrefix + placement.Key)) continue;
                placement.Gone = true;
                placement.Prop = null;
                _live.RemoveAt(i);
            }
        }

        private void Create(Vector3 player)
        {
            if (_live.Count >= Cap || !UltimoRefugio.Spawning.PropBudget.HasRoom) return;
            int created = 0;
            int reach = (int)Math.Ceiling(Show / Cell);
            int cx = (int)Math.Floor(player.X / Cell), cy = (int)Math.Floor(player.Y / Cell);
            for (int dx = -reach; dx <= reach; dx++)
                for (int dy = -reach; dy <= reach; dy++)
                {
                    if (!_grid.TryGetValue(Pack(cx + dx, cy + dy), out var cell)) continue;
                    foreach (var placement in cell)
                    {
                        if (placement.Bad || placement.Live || placement.Position.DistanceTo2D(player) > Show || IsGone(placement)) continue;
                        if (OfferCar(placement)) continue;
                        if (_live.Count >= Cap || created >= PerTick || !UltimoRefugio.Spawning.PropBudget.HasRoom) return;
                        if (TryCreate(placement)) { _live.Add(placement); created++; }
                    }
                }
        }

        private bool IsGone(MapPlacement placement)
        {
            if (placement.Gone) return true;
            if (_carried.Contains(placement.Key) || Taken != null && Taken(IdPrefix + placement.Key)) placement.Gone = true;
            return placement.Gone;
        }

        // Vehículos del XML y props con forma de coche: sitio de un coche real de escenario (se crea a menos de 110 m, con tope propio).
        private bool OfferCar(MapPlacement placement)
        {
            int kind = placement.Vehicle ? 0 : MapClassifier.CarKind(placement.Name);
            if (kind < 0) return false;
            int preferred = 0;
            if (placement.Vehicle)
            {
                var model = new Model(unchecked((int)placement.Hash));
                if (!model.IsValid || !model.IsCar) { placement.Bad = true; return true; }
                preferred = model.Hash;
            }
            ScenicCars.OfferCar(placement.Position, placement.Rotation.Z, kind, preferred, placement);
            return true;
        }

        private void OnCarTaken(object tag)
        {
            var placement = tag as MapPlacement;
            if (placement == null) return;
            placement.Gone = true;
            if (!_carried.Add(placement.Key)) return;
            try { File.AppendAllText(_carriedPath, placement.Key + Environment.NewLine); }
            catch (Exception) { /* sin disco, reaparece en la siguiente sesión */ }
        }

        private static bool TryCreate(MapPlacement placement)
        {
            var model = new Model(unchecked((int)placement.Hash));
            if (!model.IsValid) { placement.Bad = true; return false; }
            if (!model.IsLoaded)
            {
                UltimoRefugio.Diagnostics.Breadcrumb.Step("pedir modelo " + placement.Name + " m=" + placement.Hash);
                model.Request();
                if (++placement.Tries > MaxTries) placement.Bad = true;
                return false;
            }
            UltimoRefugio.Diagnostics.Breadcrumb.Step("crear prop de mapa externo " + placement.Name + " m=" + placement.Hash + " en " + placement.Position);
            var prop = World.CreatePropNoOffset(model, placement.Position, false);
            var low = new OutputArgument();
            var high = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, model.Hash, low, high);
            model.MarkAsNoLongerNeeded();
            if (prop == null) return false;
            prop.Rotation = placement.Rotation;
            // Nace congelado; los pequeños y medianos se sueltan en Settle cuando hay suelo.
            placement.Movable = !MapClassifier.FixedByName(placement.Name) && !MapClassifier.FixedBySize(low.GetResult<Vector3>(), high.GetResult<Vector3>());
            placement.Settled = false;
            prop.IsPositionFrozen = placement.Movable || placement.Frozen;
            prop.IsPersistent = true;
            placement.Prop = prop;
            return true;
        }

        private static int _delFrame;

        private static void Delete(MapPlacement placement)
        {
            if (_delFrame != Game.FrameCount)
            {
                _delFrame = Game.FrameCount;
                UltimoRefugio.Diagnostics.Breadcrumb.Step("borrar prop de mapa externo " + placement.Name + " en " + placement.Position);
            }
            if (placement.Prop != null && placement.Prop.Exists()) placement.Prop.Delete();
            placement.Prop = null;
            placement.Settled = false;
        }

        private static long KeyOf(float x, float y) => Pack((int)Math.Floor(x / Cell), (int)Math.Floor(y / Cell));

        private static long Pack(int cx, int cy) => ((long)cx << 32) ^ (uint)cy;
    }
}
