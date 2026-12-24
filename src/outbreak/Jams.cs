using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Memory;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Scenario
{
    /// <summary>Autopistas colapsadas: una barricada militar y detrás una cola enorme de coches muertos.</summary>
    internal sealed class Jams
    {
        private const float Show = 300f, Forget = 380f, Unfreeze = 14f;
        private const float CarGap = 7.5f;
        private const int PiecesPerUpdate = 16;
        private static readonly float[] Lanes = { -5.2f, 5.2f };

        // Sitios de carcasas: se cumplen con coches reales de escenario (ScenicCars), por proximidad y con tope propio.
        private static readonly string[] Shells =
        {
            "prop_rub_carwreck_2", "prop_rub_carwreck_3", "prop_rub_carwreck_5", "prop_rub_carwreck_7",
            "prop_rub_carwreck_8", "prop_rub_carwreck_9", "prop_rub_carwreck_10", "prop_rub_carwreck_11",
            "prop_rub_carwreck_12", "prop_rub_carwreck_13", "prop_rub_carwreck_14", "prop_rub_carwreck_15",
        };
        private static readonly string[] Big = { "prop_rub_buswreck_01", "prop_rub_buswreck_06", "prop_rub_trukwreck_1" };
        private static readonly VehicleHash[] Cars =
        {
            VehicleHash.Emperor2, VehicleHash.Asterope, VehicleHash.Minivan, VehicleHash.Premier, VehicleHash.Ingot,
            VehicleHash.Sadler, VehicleHash.Baller, VehicleHash.Bison, VehicleHash.Mule, VehicleHash.Bus,
            VehicleHash.Ambulance, VehicleHash.Police,
        };

        private sealed class Jam
        {
            public readonly Queue<Action> Pending = new Queue<Action>();
            public readonly List<Entity> Entities = new List<Entity>();
            // Sitios de carcasas, que ahora son coches reales de escenario (ScenicCars) y se guardan con el grupo.
            public readonly List<(Vector3 At, float Yaw, int Model)> Scenic = new List<(Vector3, float, int)>();
            public Vector3 Head;
        }

        private readonly Dictionary<int, Jam> _built = new Dictionary<int, Jam>();
        private readonly ForgottenZones _zones;

        private readonly Layout _layout;

        private readonly Corridors _corridors;
        private readonly HashSet<int> _laned = new HashSet<int>();

        public Jams(ForgottenZones zones, Layout layout, Corridors corridors)
        {
            _corridors = corridors;
            _zones = zones;
            _layout = layout;
        }

        public bool Near(Vector3 point) => _built.Values.Select(j => j.Head).Concat(_layout.Spots("jam"))
            .Any(head => head.DistanceTo2D(point) < JamSettings.Length);

        public void Update(Ped player)
        {
            var focus = Outlook.Focus(player);
            for (int i = 0; i < JamSettings.Sites.Length; i++)
            {
                var site = JamSettings.Sites[i];
                float distance = Math.Min(site.DistanceTo2D(player.Position), site.DistanceTo2D(focus));
                if (distance < Show) Lane(i);
                if (distance < Show && !_built.ContainsKey(i) && !_layout.Has("jam" + i)) Plan(i);
                else if (distance > Forget && _built.ContainsKey(i)) Demolish(i);
            }
            foreach (var pair in _built.Where(p => p.Value.Pending.Count == 0).ToList())
                if (_layout.Settle("jam" + pair.Key, pair.Value.Head, pair.Value.Entities, pair.Value.Scenic)) _built.Remove(pair.Key);
            foreach (var jam in _built.Values)
            {
                for (int n = 0; n < PiecesPerUpdate && jam.Pending.Count > 0; n++) jam.Pending.Dequeue()();
                // Al acercarse se sueltan para poder empujarlos o llevárselos.
                foreach (var vehicle in jam.Entities.OfType<Vehicle>())
                    if (vehicle.Exists() && vehicle.IsPositionFrozen && vehicle.Position.DistanceTo(player.Position) < Unfreeze)
                        vehicle.IsPositionFrozen = false;
            }
        }

        public void Clear()
        {
            foreach (int key in _built.Keys.ToList()) Demolish(key);
        }

        // El carril central queda libre, también en colas ya apuntadas.
        private void Lane(int index)
        {
            if (_laned.Contains(index) || !RoadPath.Start(JamSettings.Sites[index], out var head, out float heading)) return;
            _laned.Add(index);
            var forward = Roads.Along(heading);
            var path = RoadPath.Follow(head, forward * -1f, JamSettings.Length);
            var line = new List<Vector3> { head + forward * 12f };
            line.AddRange(path);
            var exit = path.Count > 1 ? path[path.Count - 1] - path[path.Count - 2] : forward * -1f;
            exit.Normalize();
            line.Add(path[path.Count - 1] + exit * 10f);
            var corridor = new Corridor("jam" + index, line);
            _corridors.Add(corridor);
            _layout.Carve("jam" + index, corridor);
        }

        private void Plan(int index)
        {
            // Sin nodos de carretera cargados se reintenta en la siguiente pasada.
            if (!RoadPath.Start(JamSettings.Sites[index], out var head, out float heading)) return;
            var forward = Roads.Along(heading);
            var path = RoadPath.Follow(head, forward * -1f, JamSettings.Length);
            var jam = _built[index] = new Jam { Head = head };
            var random = new Random(_zones.Seed ^ (index + 1) * 6113);
            Barricade(jam, head, heading, random);

            float carry = 10f;
            for (int s = 0; s + 1 < path.Count; s++)
            {
                var direction = path[s + 1] - path[s];
                float length = direction.Length();
                direction.Normalize();
                var side = new Vector3(-direction.Y, direction.X, 0f);
                float yaw = (float)(Math.Atan2(-direction.Y, -direction.X) * 180.0 / Math.PI) - 90f;
                for (; carry < length; carry += CarGap)
                    foreach (float lane in Lanes)
                        Piece(jam, path[s] + direction * (carry + (float)random.NextDouble() * 2f) + side * lane, yaw, random);
                carry -= length;
            }
        }

        private void Piece(Jam jam, Vector3 spot, float yaw, Random random)
        {
            int roll = random.Next(100);
            if (roll < 15 || Config.CampZones.Blocked(spot) || !Function.Call<bool>(Hash.IS_POINT_ON_ROAD, spot.X, spot.Y, spot.Z, 0)) return;
            // Algunos cruzados tras un golpe.
            float turn = yaw + (random.Next(100) < 12 ? random.Next(35, 145) : random.Next(-7, 8));
            int kind = random.Next(Cars.Length), shell = random.Next(Shells.Length), seed = random.Next();
            if (roll < 45) jam.Pending.Enqueue(() => Car(jam, spot, turn, Cars[kind], seed));
            else jam.Pending.Enqueue(() => Prop(jam, Shells[shell], spot, turn));
        }

        private void Barricade(Jam jam, Vector3 head, float heading, Random random)
        {
            var across = Roads.Across(heading);
            var along = Roads.Along(heading);
            if (Config.CampZones.Blocked(head, Config.CampZones.Clear + 11f)) return;
            jam.Pending.Enqueue(() =>
            {
                var props = new List<Prop>();
                WallBuilder.Line(props, head - across * 11f, head + across * 11f, WallStyle.Concrete, 1);
                WallBuilder.Line(props, head - across * 11f + along * 5f, head + across * 11f + along * 5f, WallStyle.Hesco, 2);
                WallBuilder.Place(props, "prop_worklight_03b", head - across * 8f - along * 3f, heading);
                WallBuilder.Place(props, "prop_worklight_03b", head + across * 8f - along * 3f, heading);
                _corridors.Cut(props);
                jam.Entities.AddRange(props);
            });
            int big = random.Next(Big.Length);
            jam.Pending.Enqueue(() => Prop(jam, Big[big], head - along * 6f + across * 3f, heading + 70f));
        }

        private void Prop(Jam jam, string name, Vector3 spot, float heading)
        {
            if (_corridors.Blocks(Game.GenerateHash(name), spot, new Vector3(0f, 0f, heading))) return;
            if (ScenicCars.IsShell(name))
            {
                jam.Scenic.Add((spot, heading, Game.GenerateHash(name)));
                ScenicCars.Offer(spot, heading, name);
                return;
            }
            var prop = Spawn.Prop(name, spot, heading);
            if (prop != null) jam.Entities.Add(prop);
        }

        private void Car(Jam jam, Vector3 spot, float heading, VehicleHash kind, int seed)
        {
            var player = Game.Player.Character;
            // Por encima del cupo, o donde ya dejaste uno, no va otro.
            if (spot.DistanceTo2D(player.Position) < 8f || Memory.MovedThings.Claimed(spot)
                || _corridors.Blocks(new Model(kind).Hash, spot, new Vector3(0f, 0f, heading))
                || !Pools.SceneryVehicleRoom
                || Function.Call<bool>(Hash.IS_ANY_VEHICLE_NEAR_POINT, spot.X, spot.Y, spot.Z, 2.5f)) return;
            var model = new Model(kind);
            if (!model.Request(500)) return;
            var vehicle = World.CreateVehicle(model, spot + new Vector3(0f, 0f, 0.6f), heading);
            model.MarkAsNoLongerNeeded();
            if (vehicle == null || !vehicle.Exists()) return;
            vehicle.IsPersistent = true;
            vehicle.PlaceOnGround();
            Wreck.Break(vehicle, new Random(seed));
            Function.Call(Hash.SET_ENTITY_LOD_DIST, vehicle, 300);
            vehicle.IsPositionFrozen = true;
            jam.Entities.Add(vehicle);
        }

        private void Demolish(int index)
        {
            var current = Game.Player.Character.CurrentVehicle;
            foreach (var entity in _built[index].Entities.Where(e => e.Exists()))
            {
                if (current != null && entity.Handle == current.Handle) entity.MarkAsNoLongerNeeded();
                else if (!(entity is Vehicle moved && Memory.MovedThings.Is(moved))) entity.Delete();
            }
            _built.Remove(index);
        }
    }
}
