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
        private readonly ForgottenZones _zones;
        private readonly string _path;
        private readonly Grounding _grounding;

        public Layout(ForgottenZones zones, string path, Grounding grounding)
        {
            _grounding = grounding;
            _zones = zones;
            _path = path;
        }

        public void Load()
        {
            _groups.Clear();
            foreach (var piece in WorldFile.Read<LayoutPiece>(_path, _zones.Seed) ?? new List<LayoutPiece>())
            {
                // Muros de una versión anterior, que se apuntaban repetidos.
                if (piece.grupo.StartsWith("wall") || piece.grupo.StartsWith("muro") || piece.grupo.StartsWith("cerco") || piece.grupo.StartsWith("valla")
                    || Config.StrongholdSettings.Retired.Contains(piece.grupo)) continue;
                if (!_groups.TryGetValue(piece.grupo, out var list)) _groups[piece.grupo] = list = new List<LayoutPiece>();
                list.Add(piece);
            }
            ClearCamps();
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

        private void Write() => WorldFile.Write(_path, _zones.Seed, _groups.Values.SelectMany(g => g));

        public bool Has(string group) => _groups.ContainsKey(group);

        /// <summary>Dónde está cada pieza apuntada.</summary>
        public IEnumerable<Vector3> Pieces => _groups.Values.SelectMany(g => g).Select(p => p.At);

        /// <summary>Quita lo apuntado que invada un carril de camiones.</summary>
        public void Carve(string group, Scenario.Corridor corridor)
        {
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
        public bool Settle(string group, Vector3 center, IReadOnlyCollection<Entity> entities)
        {
            if (entities.Count == 0 || Has(group) || center.DistanceTo2D(Game.Player.Character.Position) > Near) return false;
            if (!_seen.TryGetValue(group, out int since)) _seen[group] = since = Game.GameTime;
            if (Game.GameTime - since < SettleMs) return false;
            var pieces = new List<LayoutPiece>();
            foreach (var entity in entities.Where(e => e.Exists()))
            {
                if (!group.StartsWith("muralla") && CampZones.Blocked(entity.Position))
                {
                    entity.Delete();
                    continue;
                }
                if (entity is Vehicle vehicle && vehicle.IsPositionFrozen) vehicle.PlaceOnGround();
                pieces.Add(LayoutPiece.Of(group, pieces.Count, entity));
            }
            _groups[group] = pieces;
            _seen.Remove(group);
            Write();
            return true;
        }

        public void Update(Ped player)
        {
            Claim(player);
            var focus = Outlook.Focus(player);
            var wanted = new List<(float Distance, LayoutPiece Piece)>();
            foreach (var piece in _groups.Values.SelectMany(g => g))
            {
                float distance = Math.Min(piece.At.DistanceTo2D(player.Position), piece.At.DistanceTo2D(focus));
                float show = piece.vehiculo ? VehicleShow : PropShow;
                if (piece.Live != null && (!piece.Live.Exists() || distance > show + Slack)) Remove(piece);
                if (piece.Live == null)
                {
                    if (distance < show) wanted.Add((distance, piece));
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
            int built = 0;
            foreach (var item in wanted.OrderBy(w => w.Distance))
            {
                if (built >= PerUpdate) return;
                bool vehicle = item.Piece.vehiculo;
                if (vehicle && !Pools.VehicleRoom) continue;
                if (!Create(item.Piece)) continue;
                built++;
                if (vehicle) Pools.AddVehicle();
            }
        }

        public void Clear()
        {
            foreach (var piece in _groups.Values.SelectMany(g => g)) Remove(piece);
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
                group.Value.Remove(taken);
                Write();
                return;
            }
        }

        private bool Create(LayoutPiece piece)
        {
            var at = piece.At;
            if (at.DistanceTo(Game.Player.Character.Position) < 8f
                // Ni encima de un camión que esté pasando.
                || Function.Call<bool>(Hash.IS_ANY_VEHICLE_NEAR_POINT, at.X, at.Y, at.Z, piece.vehiculo ? 1.5f : 3f)) return false;
            var model = new Model(piece.modelo);
            if (!model.IsValid || !model.Request(500)) return false;
            Entity entity = piece.vehiculo ? (Entity)World.CreateVehicle(model, at) : World.CreatePropNoOffset(model, at, false);
            model.MarkAsNoLongerNeeded();
            if (entity == null) return false;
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
                else piece.Live.Delete();
            }
            piece.Live = null;
        }
    }
}
