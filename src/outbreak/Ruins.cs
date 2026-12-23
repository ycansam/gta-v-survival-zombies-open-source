using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Scenario
{
    /// <summary>Restos fijos: en una misma partida cada celda del mapa sale siempre igual.</summary>
    internal sealed class Ruins
    {
        private const float Cell = 45f, Show = 260f, Forget = 310f, Clear_ = 12f;
        private const int BuildsPerUpdate = 6;
        // Altura fija para buscar la calle: si dependiera del jugador, saldría distinto cada vez.
        private const float SearchHeight = 30f;

        private readonly ForgottenZones _zones;

        private readonly Jams _jams;

        private readonly Layout _layout;

        public Ruins(ForgottenZones zones, Jams jams, Layout layout)
        {
            _layout = layout;
            _zones = zones;
            _jams = jams;
        }

        private sealed class Scene
        {
            public Vector3 Center;
            public readonly List<Entity> Entities = new List<Entity>();
            public readonly List<(Vector3 At, float Yaw, int Model)> Scenic = new List<(Vector3, float, int)>();
            public int Smoke;
        }

        private readonly Dictionary<(int X, int Y), Scene> _scenes = new Dictionary<(int, int), Scene>();

        /// <summary>Puntos donde hay restos; las hordas se juntan alrededor.</summary>
        public IEnumerable<Vector3> Spots => _scenes.Values.Select(s => s.Center).Concat(_layout.Spots("ruin")
            .Where(p => p.DistanceTo2D(Game.Player.Character.Position) < Forget));

        /// <summary>La última pasada no encontró nada nuevo que poner.</summary>
        public bool Settled { get; private set; }

        public void Update(Ped player)
        {
            Settled = false;
            var here = Outlook.Focus(player);
            int perPass = Outlook.Fast(player) ? BuildsPerUpdate * 2 : BuildsPerUpdate;
            foreach (var pair in _scenes.Where(p => p.Value.Center.DistanceTo2D(here) > Forget && p.Value.Center.DistanceTo2D(player.Position) > Forget).ToList())
                Remove(pair.Key);

            foreach (var pair in _scenes)
            {
                // Lo apuntado pasa al almacén; el humo y los cuerpos siguen siendo de la escena.
                var solid = pair.Value.Entities.Where(e => e is Vehicle || e is Prop).ToList();
                if (_layout.Settle(Name(pair.Key), pair.Value.Center, solid, pair.Value.Scenic))
                    pair.Value.Entities.RemoveAll(solid.Contains);
            }

            int built = 0, reach = (int)(Show / Cell);
            int cx = (int)Math.Floor(here.X / Cell), cy = (int)Math.Floor(here.Y / Cell);
            // De dentro hacia fuera: lo cercano aparece primero.
            var cells = from x in Enumerable.Range(cx - reach, reach * 2 + 1)
                        from y in Enumerable.Range(cy - reach, reach * 2 + 1)
                        orderby (x - cx) * (x - cx) + (y - cy) * (y - cy)
                        select (X: x, Y: y);
            Settled = true;
            foreach (var cell in cells)
            {
                if (built >= perPass) return;
                if (_scenes.ContainsKey(cell) || _layout.Has(Name(cell))) continue;
                if (!Candidate(cell, out var random, out int chance, out var road, out float heading)) continue;
                // No aparece delante de las narices, ni en zona olvidada, ni encima de otra escena.
                if (road.DistanceTo(player.Position) < Clear_ || Spawn.InFace(road) || _zones.Contains(road) || Crowded(cell, road) || _jams.Near(road) || SafeZones.Contains(road) || _layout.Avoid != null && _layout.Avoid(road)
                    || OutpostSettings.All.Any(o => o.Position.DistanceTo(road) < 45f)) continue;
                // En autopista casi siempre hay atasco; en calle, restos sueltos en menos de la mitad.
                bool highway = Wrecks.OnHighway(road);
                if (!highway && chance >= 65) continue;
                // Sin cupo se deja para luego: cambiar atasco por coche suelto no sería lo mismo.
                if (highway && !Pools.SceneryVehicleRoom) continue;
                _scenes[cell] = highway ? Jam(road, heading, random) : Build(road, heading, random);
                // Sobre la ruta de un transporte no se queda nada.
                _layout.Lanes?.Cut(_scenes[cell].Entities);
                built++;
                Settled = false;
            }
        }

        private static string Name((int X, int Y) cell) => $"ruin{cell.X};{cell.Y}";

        private bool Candidate((int X, int Y) cell, out Random random, out int chance, out Vector3 road, out float heading)
        {
            random = new Random(_zones.Seed ^ cell.X * 73856093 ^ cell.Y * 19349663);
            chance = random.Next(0, 100);
            var near = new Vector3((cell.X + (float)random.NextDouble()) * Cell,
                (cell.Y + (float)random.NextDouble()) * Cell, SearchHeight);
            road = Vector3.Zero;
            heading = 0f;
            return chance < 85 && Spawn.Road(near, out road, out heading);
        }

        // Entre dos celdas que caen en el mismo tramo gana siempre la misma.
        private bool Crowded((int X, int Y) cell, Vector3 road)
        {
            foreach (var other in new[] { (cell.X - 1, cell.Y - 1), (cell.X - 1, cell.Y), (cell.X - 1, cell.Y + 1), (cell.X, cell.Y - 1) })
                if (Candidate(other, out _, out _, out var there, out _) && there.DistanceTo(road) < 25f) return true;
            return false;
        }

        public void Clear()
        {
            foreach (var key in _scenes.Keys.ToList()) Remove(key);
        }

        private static Scene Build(Vector3 road, float heading, Random random)
        {
            var scene = new Scene { Center = road };
            Keep(scene, Wrecks.Create(Offset(road, random, 0f, 3f), heading + random.Next(-60, 60), random,
                random.Next(0, 6) == 0));
            // A veces un segundo vehículo volcado encima del primero.
            if (random.Next(0, 3) == 0) Keep(scene, Wrecks.Create(Offset(road, random, 4f, 7f), random.Next(0, 360), random, false));
            if (random.Next(0, 3) == 0)
            {
                string shell = "prop_rub_carwreck_" + random.Next(7, 16);
                var spot = Offset(road, random, 4f, 9f);
                float yaw = random.Next(0, 360);
                scene.Scenic.Add((spot, yaw, Game.GenerateHash(shell)));
                ScenicCars.Offer(spot, yaw, shell);
            }
            if (random.Next(0, 2) == 0) Keep(scene, Corpse(Offset(road, random, 2f, 5f)));
            if (random.Next(0, 4) == 0) Keep(scene, Spawn.Prop("prop_beach_fire", Offset(road, random, 3f, 6f), 0f));
            if (random.Next(0, 4) == 0) scene.Smoke = Smoke(road);
            return scene;
        }

        // Fila de coches en varios carriles, algunos cruzados y alguno aún en marcha.
        private static Scene Jam(Vector3 road, float heading, Random random)
        {
            var scene = new Scene { Center = road };
            var across = Roads.Across(heading);
            var along = Roads.Along(heading);
            int cars = random.Next(4, 8);
            for (int i = 0; i < cars; i++)
            {
                var spot = road + along * ((i / 2 - cars / 4) * 8f) + across * ((i % 2 == 0 ? -3.5f : 3.5f));
                bool running = random.Next(0, 5) == 0;
                float turn = !running && random.Next(0, 4) == 0 ? random.Next(40, 140) : random.Next(-8, 9);
                Keep(scene, Wrecks.Create(spot, heading + turn, random, running));
            }
            if (random.Next(0, 2) == 0) Keep(scene, Corpse(Offset(road, random, 5f, 9f)));
            if (random.Next(0, 3) == 0) scene.Smoke = Smoke(road);
            return scene;
        }

        private static Vector3 Offset(Vector3 center, Random random, float min, float max)
        {
            double angle = random.NextDouble() * Math.PI * 2;
            float distance = min + (float)random.NextDouble() * (max - min);
            return center + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * distance;
        }

        private static Ped Corpse(Vector3 position)
        {
            var ped = World.CreateRandomPed(position);
            if (ped == null) return null;
            ped.IsPersistent = true;
            Function.Call(Hash.APPLY_PED_DAMAGE_PACK, ped, "BigHitByVehicle", 0f, 1f);
            ped.Kill();
            return ped;
        }

        private static int Smoke(Vector3 at)
        {
            Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core");
            if (!Function.Call<bool>(Hash.HAS_NAMED_PTFX_ASSET_LOADED, "core")) return 0;
            Function.Call(Hash.USE_PARTICLE_FX_ASSET, "core");
            return Function.Call<int>(Hash.START_PARTICLE_FX_LOOPED_AT_COORD, "ent_amb_smoke_foundry",
                at.X, at.Y, at.Z, 0f, 0f, 0f, 1f, false, false, false, false);
        }

        private static void Keep(Scene scene, Entity entity)
        {
            if (entity != null) scene.Entities.Add(entity);
        }

        private void Remove((int X, int Y) key)
        {
            var scene = _scenes[key];
            var current = Game.Player.Character.CurrentVehicle;
            foreach (var entity in scene.Entities.Where(e => e.Exists()))
            {
                if (current != null && entity.Handle == current.Handle) entity.MarkAsNoLongerNeeded();
                else if (!(entity is Vehicle moved && Memory.MovedThings.Is(moved))) entity.Delete();
            }
            if (scene.Smoke != 0) Function.Call(Hash.STOP_PARTICLE_FX_LOOPED, scene.Smoke, false);
            _scenes.Remove(key);
        }
    }
}
