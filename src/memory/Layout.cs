using UltimoRefugio.Spawning;
using UltimoRefugio.Config;
using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Memory
{
    /// <summary>
    /// Memoria del decorado: cada grupo se apunta la primera vez que se ve colocado de cerca y
    /// desde entonces aparece igual, y desde lejos.
    /// </summary>
    internal sealed class Layout
    {
        private const float PropShow = 600f, VehicleShow = 300f, Slack = 60f, Near = 100f, Unfreeze = 14f;
        private const int SettleMs = 10000, PerUpdate = 40;

        private readonly Dictionary<string, List<LayoutPiece>> _groups = new Dictionary<string, List<LayoutPiece>>();
        private readonly Dictionary<string, int> _seen = new Dictionary<string, int>();
        // Piezas que el jugador se ha llevado: siguen en el archivo del mundo y es la partida guardada la que dice cuáles faltan.
        private readonly Dictionary<string, LayoutPiece> _gone = new Dictionary<string, LayoutPiece>();
        private readonly ForgottenZones _zones;
        private readonly string _path;
        private readonly Grounding _grounding;

        public Layout(ForgottenZones zones, string path, Grounding grounding)
        {
            _grounding = grounding;
            _zones = zones;
            _path = path;
            // Si el jugador se lleva el coche de una carcasa antigua, esa pieza deja de existir en el almacén.
            Scenario.ScenicCars.Taken += tag => { if (tag is LayoutPiece piece) Release(piece); };
        }

        private void Release(LayoutPiece piece)
        {
            if (_groups.TryGetValue(piece.grupo, out var list)) Take(list, piece);
        }

        private void Take(List<LayoutPiece> list, LayoutPiece piece)
        {
            if (!list.Remove(piece)) return;
            piece.Live = null;
            _gone[Key(piece)] = piece;
        }

        public string SaveLine => "gone=" + string.Join(",", _gone.Keys);
        public int GoneCount => _gone.Count;

        public void Load(IEnumerable<string> gone)
        {
            _groups.Clear();
            _gone.Clear();
            var taken = new HashSet<string>(gone);
            foreach (var piece in WorldFile.Read<LayoutPiece>(_path, _zones.Seed) ?? new List<LayoutPiece>())
            {
                // Muros de una versión anterior, que se apuntaban repetidos.
                if (piece.grupo.StartsWith("wall") || piece.grupo.StartsWith("muro") || piece.grupo.StartsWith("cerco") || piece.grupo.StartsWith("valla")
                    || Config.StrongholdSettings.Retired.Contains(piece.grupo)) continue;
                if (!_groups.TryGetValue(piece.grupo, out var list)) _groups[piece.grupo] = list = new List<LayoutPiece>();
                if (taken.Contains(Key(piece))) _gone[Key(piece)] = piece;
                else list.Add(piece);
            }
            ClearCamps();
            // Si ya hay rutas de transportes, lo que traiga el almacén encima de ellas se quita.
            if (Lanes != null) foreach (var lane in Lanes.All.ToList()) CarveAll("ruin", lane);
        }

        // Partidas anteriores dejaron restos donde ahora hay campamento.
        private void ClearCamps()
        {
            bool changed = false;
            foreach (var name in _groups.Keys.ToList())
            {
                var pieces = _groups[name];
                if (name.StartsWith("muralla"))
                {
                    // La muralla que invade un campamento se levanta de nuevo.
                    if (!pieces.Any(p => CampZones.Blocked(p.At, CampZones.Interior))) continue;
                    pieces.Clear();
                }
                else if (pieces.RemoveAll(p => CampZones.Blocked(p.At)) == 0) continue;
                if (pieces.Count == 0) _groups.Remove(name);
                changed = true;
            }
            if (changed) Write();
        }

        private void Write() => WorldFile.Write(_path, _zones.Seed, _groups.Values.SelectMany(g => g).Concat(_gone.Values));

        /// <summary>Las rutas de los transportes: lo que se apunte encima, se descarta.</summary>
        public Scenario.RouteLanes Lanes { get; set; }

        /// <summary>Zonas donde ahora no se puede aparecer (bajo un camión y su escolta).</summary>
        public Func<Vector3, bool> Avoid { get; set; }

        /// <summary>Recibe lo colocado que alguien ha movido; si lo acepta, deja de ser del almacén y se queda donde está.</summary>
        public Func<Entity, bool> HandOff { get; set; }

        /// <summary>
        /// Quita de los grupos que empiezan así las piezas que caen sobre un carril, y lo escribe una sola vez.
        /// La primera vez deja una copia del decorado tal como estaba.
        /// </summary>
        public int CarveAll(string prefix, Scenario.Corridor corridor)
        {
            // Desactivado: ningún objeto del mapa se quita por estar en la ruta de un camión.
            if (true) return 0;
            int removed = 0;
            foreach (var pieces in _groups.Where(g => g.Key.StartsWith(prefix) && g.Value.Count > 0).Select(g => g.Value).ToList())
            {
                corridor.Along(pieces[0].At, out float lateral);
                if (lateral > 60f) continue;
                var inside = pieces.Where(p => corridor.Hits(p.modelo, p.At, p.Turn)).ToList();
                foreach (var piece in inside)
                {
                    Remove(piece);
                    pieces.Remove(piece);
                }
                removed += inside.Count;
            }
            if (removed == 0) return 0;
            string backup = _path + ".antes-ruinas";
            if (!System.IO.File.Exists(backup) && System.IO.File.Exists(_path)) System.IO.File.Copy(_path, backup);
            Write();
            return removed;
        }

        /// <summary>Piezas del decorado que tienen ahora su entidad en el mundo.</summary>
        public int LiveCount => _groups.Values.Sum(g => g.Count(p => p.Live != null));

        public bool Has(string group) => _groups.ContainsKey(group);

        /// <summary>Dónde está cada pieza apuntada.</summary>
        public IEnumerable<Vector3> Pieces => _groups.Values.SelectMany(g => g).Select(p => p.At);

        /// <summary>Las piezas de todos los grupos que no empiecen así.</summary>
        public IEnumerable<Vector3> PiecesOutside(string prefix) =>
            _groups.Where(g => !g.Key.StartsWith(prefix)).SelectMany(g => g.Value).Select(p => p.At);

        /// <summary>Las piezas (con su modelo) de los grupos que no empiecen así.</summary>
        internal IEnumerable<LayoutPiece> PlacedOutside(string prefix) =>
            _groups.Where(g => !g.Key.StartsWith(prefix)).SelectMany(g => g.Value);

        /// <summary>Las piezas a menos de r metros (en planta) de un punto.</summary>
        internal IEnumerable<LayoutPiece> PlacedNear(Vector3 at, float r) =>
            _groups.Values.SelectMany(g => g).Where(p => p.At.DistanceTo2D(at) < r).OrderBy(p => p.At.DistanceTo2D(at));

        /// <summary>El centro de cada grupo cuyo nombre empiece así (una escena entera, no sus piezas).</summary>
        public IEnumerable<Vector3> Centers(string prefix) =>
            _groups.Where(g => g.Key.StartsWith(prefix) && g.Value.Count > 0)
                .Select(g => g.Value.Aggregate(Vector3.Zero, (sum, p) => sum + p.At) / g.Value.Count);

        /// <summary>Quita lo apuntado que invada un carril de camiones.</summary>
        public void Carve(string group, Scenario.Corridor corridor)
        {
            // Desactivado: ningún objeto del mapa se quita por estar en la ruta de un camión.
            if (true) return;
            if (!_groups.TryGetValue(group, out var pieces)) return;
            var inside = pieces.Where(p => corridor.Hits(p.modelo, p.At, p.Turn)).ToList();
            if (inside.Count == 0) return;
            foreach (var piece in inside)
            {
                Remove(piece);
                pieces.Remove(piece);
            }
            Write();
        }

        /// <summary>Un punto de cada grupo cuyo nombre empiece así.</summary>
        public IEnumerable<Vector3> Spots(string prefix) =>
            _groups.Where(g => g.Key.StartsWith(prefix) && g.Value.Count > 0).Select(g => g.Value[0].At);

        /// <summary>
        /// Apunta un grupo recién generado cuando lleva un rato asentado cerca del jugador. Desde
        /// entonces es del almacén: quien lo creó debe soltarlo.
        /// </summary>
        public bool Settle(string group, Vector3 center, IReadOnlyCollection<Entity> entities,
            IReadOnlyCollection<(Vector3 At, float Yaw, int Model)> scenic = null)
        {
            if (entities.Count + (scenic?.Count ?? 0) == 0 || Has(group) || center.DistanceTo2D(Game.Player.Character.Position) > Near) return false;
            if (!_seen.TryGetValue(group, out int since)) _seen[group] = since = Game.GameTime;
            if (Game.GameTime - since < SettleMs) return false;
            var pieces = new List<LayoutPiece>();
            var ride = Game.Player.Character.CurrentVehicle;
            foreach (var stale in _gone.Keys.Where(k => k.StartsWith(group + "#")).ToList()) _gone.Remove(stale);
            // Un coche ya movido lo recuerda ParkedCars: apuntarlo aquí lo duplicaría al cargar.
            foreach (var entity in entities.Where(e => e.Exists() && !(e is Vehicle used && (used == ride || MovedThings.Is(used)))))
            {
                if (!group.StartsWith("muralla") && CampZones.Blocked(entity.Position))
                {
                    entity.Delete();
                    continue;
                }
                if (entity is Vehicle vehicle && vehicle.IsPositionFrozen) vehicle.PlaceOnGround();
                pieces.Add(LayoutPiece.Of(group, pieces.Count, entity));
            }
            // Sitios de coches de escenario (carcasas): se guardan con el modelo de carcasa y se crean como coches reales.
            if (scenic != null)
                foreach (var s in scenic)
                    pieces.Add(new LayoutPiece { grupo = group, n = pieces.Count, modelo = s.Model, x = s.At.X, y = s.At.Y, z = s.At.Z, rz = s.Yaw });
            _groups[group] = pieces;
            _seen.Remove(group);
            Write();
            return true;
        }

        public void Update(Ped player)
        {
            ObjectCatalog.Flush();
            Claim(player);
            var focus = Outlook.Focus(player);
            var wanted = new List<(float Distance, LayoutPiece Piece)>();
            List<LayoutPiece> handed = null;
            foreach (var piece in _groups.Values.SelectMany(g => g))
            {
                float distance = Math.Min(piece.At.DistanceTo2D(player.Position), piece.At.DistanceTo2D(focus));
                // Carcasas antiguas (props negros): ahora son sitios de coches reales de escenario.
                if (!piece.vehiculo && Scenario.ScenicCars.IsShell(piece.modelo))
                {
                    if (distance < Scenario.ScenicCars.Reach) Scenario.ScenicCars.Offer(piece.At, piece.Turn.Z, piece.modelo, piece);
                    continue;
                }
                float show = piece.vehiculo ? VehicleShow : PropShow;
                if (piece.Live != null && (!piece.Live.Exists() || distance > show + Slack)) Remove(piece);
                if (piece.Live == null)
                {
                    if (distance < show) wanted.Add((distance, piece));
                    continue;
                }
                ObjectCatalog.Observe(piece.Live);
                // Si algo lo ha movido de donde se puso, cede: se puede empujar.
                if (!piece.Moved && piece.Live.Position.DistanceTo2D(piece.At) > 1.5f)
                {
                    piece.Moved = true;
                    ObjectCatalog.Pushed(piece.modelo);
                }
                if (piece.Live is Vehicle wreck && wreck.IsDead) MovedThings.Keep(wreck);
                // Lo movido o destrozado se queda como está: el sitio original ya no lo vuelve a crear.
                if (piece.Live is Vehicle known && MovedThings.Is(known) || piece.Moved && HandOff != null && HandOff(piece.Live))
                {
                    (handed ?? (handed = new List<LayoutPiece>())).Add(piece);
                    continue;
                }
                if (piece.Live is Prop solid && distance < Near) Lower(solid);
                if (!(piece.Live is Vehicle car) || !car.IsPositionFrozen) continue;
                if (distance < Unfreeze)
                {
                    car.IsVisible = true;
                    car.IsPositionFrozen = false;
                }
                else if (!car.IsVisible) _grounding.Settle(car, Key(piece));
            }
            if (handed != null)
                foreach (var piece in handed)
                    if (_groups.TryGetValue(piece.grupo, out var list)) Take(list, piece);
            int built = 0;
            foreach (var item in wanted.OrderBy(w => w.Distance))
            {
                if (built >= PerUpdate) return;
                bool vehicle = item.Piece.vehiculo;
                if (vehicle && !Pools.SceneryVehicleRoom) continue;
                if (!Create(item.Piece)) continue;
                built++;
                if (vehicle) Pools.AddVehicle();
            }
        }

        public void Clear()
        {
            foreach (var piece in _groups.Values.SelectMany(g => g)) Remove(piece);
        }

        /// <summary>Al guardar: el vehículo que ya recuerda ParkedCars deja de ser del almacén, o al cargar saldrían dos.</summary>
        public void Reconcile()
        {
            foreach (var list in _groups.Values)
                foreach (var piece in list.Where(p => p.Live is Vehicle car && car.Exists() && MovedThings.Is(car)).ToList())
                    Take(list, piece);
        }

        /// <summary>Al cargar: lo colocado alrededor, antes de poner al jugador (también lo que quede bajo sus pies).</summary>
        public void Raise(Vector3 around, float radius)
        {
            foreach (var piece in _groups.Values.SelectMany(g => g)
                         .Where(p => p.Live == null && (p.vehiculo || !Scenario.ScenicCars.IsShell(p.modelo)) && p.At.DistanceTo(around) < radius)
                         .OrderBy(p => p.At.DistanceTo(around)).ToList())
                if (Create(piece, true) && piece.vehiculo) Pools.AddVehicle();
        }

        // Un vehículo del decorado que el jugador se lleva deja de pertenecer a su sitio.
        private void Claim(Ped player)
        {
            var ride = player.CurrentVehicle;
            if (ride == null) return;
            foreach (var group in _groups)
            {
                var taken = group.Value.FirstOrDefault(p => p.Live != null && p.Live.Handle == ride.Handle);
                if (taken == null) continue;
                ride.IsPositionFrozen = false;
                Take(group.Value, taken);
                return;
            }
        }

        private bool Create(LayoutPiece piece, bool exact = false)
        {
            var at = piece.At;
            if (piece.vehiculo && MovedThings.Claimed(at)) return false;
            if (!exact && (at.DistanceTo(Game.Player.Character.Position) < 8f || Spawn.InFace(at) || Avoid != null && Avoid(at)
                // Ni encima de un camión que esté pasando.
                || Function.Call<bool>(Hash.IS_ANY_VEHICLE_NEAR_POINT, at.X, at.Y, at.Z, piece.vehiculo ? 1.5f : 3f))) return false;
            var model = new Model(piece.modelo);
            if (!model.IsValid || !model.Request(500)) return false;
            UltimoRefugio.Diagnostics.Breadcrumb.Step((piece.vehiculo ? "crear vehiculo " : "crear pieza ") + piece.modelo + " en " + at);
            Entity entity = piece.vehiculo ? (Entity)World.CreateVehicle(model, at) : World.CreatePropNoOffset(model, at, false);
            model.MarkAsNoLongerNeeded();
            if (entity == null || !entity.Exists()) return false;
            entity.IsPersistent = true;
            // Exactamente donde estaba y quieto: a lo lejos no hay suelo que lo sostenga.
            entity.PositionNoOffset = at;
            entity.Rotation = piece.Turn;
            entity.IsPositionFrozen = true;
            Function.Call(Hash.SET_ENTITY_LOD_DIST, entity, 600);
            if (entity is Vehicle vehicle)
            {
                Condition(vehicle, piece);
                _grounding.Settle(vehicle, Key(piece));
            }
            piece.Live = entity;
            return true;
        }

        private static string Key(LayoutPiece piece) => piece.grupo + "#" + piece.n;

        private static void Condition(Vehicle vehicle, LayoutPiece piece)
        {
            if (!piece.encendido) Wreck.Break(vehicle, new Random((int)piece.At.X * 7919 ^ (int)piece.At.Y));
            else
            {
                Function.Call(Hash.SET_VEHICLE_ENGINE_ON, vehicle, true, true, false);
                Function.Call(Hash.SET_VEHICLE_LIGHTS, vehicle, 2);
            }
        }

        private static void Lower(Prop prop)
        {
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, prop.Model.Hash, min, max);
            float bottom = prop.Position.Z + min.GetResult<Vector3>().Z;
            if (!Spawn.Ground(prop.Position, out var ground)) return;
            float gap = bottom - ground.Z;
            if (gap > 0.2f && gap < 6f) prop.PositionNoOffset = prop.Position - new Vector3(0f, 0f, gap);
        }

        private static void Remove(LayoutPiece piece)
        {
            if (piece.Live != null && piece.Live.Exists())
            {
                if (Game.Player.Character.CurrentVehicle?.Handle == piece.Live.Handle) piece.Live.MarkAsNoLongerNeeded();
                else if (!(piece.Live is Vehicle moved && MovedThings.Is(moved))) piece.Live.Delete();
            }
            piece.Live = null;
        }
    }
}
