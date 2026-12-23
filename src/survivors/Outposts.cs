using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Saves.Roster;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Survivors
{
    /// <summary>Puestos armados. Uno cuyos defensores caen no se repuebla en la sesión.</summary>
    internal sealed class Outposts
    {
        private static readonly string[] Soldiers = { "s_m_y_marine_01", "s_m_y_marine_03", "s_m_y_blackops_01" };

        private readonly Dictionary<Outpost, List<Ped>> _active = new Dictionary<Outpost, List<Ped>>();
        private readonly HashSet<Outpost> _fallen = new HashSet<Outpost>();
        private readonly HashSet<Outpost> _waited = new HashSet<Outpost>();
        private readonly List<Blip> _blips = new List<Blip>();
        private readonly Factions _factions;
        private readonly Dictionary<string, int> _losses = new Dictionary<string, int>();

        /// <summary>Bajas de cada puesto: quien murió o se fue contigo no vuelve.</summary>
        public string SaveLine => "losses=" + string.Join(",", OutpostSettings.All
            .Select(o => (o.Name, Count: Lost(o))).Where(o => o.Count > 0).Select(o => $"{o.Name}:{o.Count}"));

        public void Restore(IEnumerable<string> entries)
        {
            foreach (var parts in entries.Select(e => e.Split(new[] { ':' })))
                if (parts.Length >= 2 && int.TryParse(parts[parts.Length - 1], out int count))
                    _losses[string.Join(":", parts.Take(parts.Length - 1))] = count;
        }

        private static int Size(Outpost outpost) => outpost.Checkpoint ? OutpostSettings.CheckpointSize
            : outpost.Military ? OutpostSettings.MilitarySize : OutpostSettings.CivilSize;

        private int Lost(Outpost outpost)
        {
            _losses.TryGetValue(outpost.Name, out int lost);
            if (_active.TryGetValue(outpost, out var group)) lost += group.Count(p => !p.Exists() || p.IsDead);
            return Math.Min(lost, Size(outpost));
        }

        public Outposts(Factions factions) => _factions = factions;

        // Dónde estaba cada defensor vivo de los puestos que ahora no tienen cuerpo.
        private readonly Dictionary<string, List<ActorRecord>> _saved = new Dictionary<string, List<ActorRecord>>();

        public string PostsLine => GroupRecord.Line("posts", OutpostSettings.All.Select(o =>
        {
            var record = new GroupRecord(o.Name);
            if (_active.TryGetValue(o, out var group)) record.Actors.AddRange(Living(group));
            else if (_saved.TryGetValue(o.Name, out var saved)) record.Actors.AddRange(saved);
            return record;
        }).Where(r => r.Actors.Count > 0));

        public void RestorePosts(IEnumerable<string> entries)
        {
            foreach (var record in GroupRecord.List(entries)) _saved[record.Head[0]] = record.Actors;
        }

        private static IEnumerable<ActorRecord> Living(IEnumerable<Ped> group) => group.Where(p => p.Exists() && !p.IsDead).Select(Actors.Capture);

        public Memory.SiteMemory Sites { get; set; }

        public IEnumerable<Ped> Members => _active.Values.SelectMany(g => g);

        public static bool IsSoldier(Ped ped) => Soldiers.Any(name => Game.GenerateHash(name) == ped.Model.Hash);

        public void Mark()
        {
            foreach (var outpost in OutpostSettings.All)
            {
                var blip = World.CreateBlip(outpost.Position);
                Diagnostics.Discovery.Track(blip, outpost.Position);
                blip.Color = outpost.Military ? BlipColor.Blue : BlipColor.Yellow;
                blip.Name = outpost.Name;
                blip.IsShortRange = false;
                _blips.Add(blip);
            }
        }

        public void Update(Ped player, IEnumerable<Scenario.Enclosure> walls)
        {
            foreach (var outpost in OutpostSettings.All)
            {
                float distance = outpost.Position.DistanceTo(player.Position);
                if (_active.TryGetValue(outpost, out var group))
                {
                    if (group.Count > 0 && group.All(p => !p.Exists() || p.IsDead)) _fallen.Add(outpost);
                    if (distance > WorldSettings.SceneLoadRadius) Dismiss(outpost);
                }
                else if (distance < OutpostSettings.PeopleRadius && !_fallen.Contains(outpost))
                {
                    var wall = walls.FirstOrDefault(w => w.Center == outpost.Position);
                    // Las bases esperan a tener muro para apostar la guardia en sus entradas.
                    bool wantsWall = outpost.Military && !outpost.Checkpoint;
                    if (wall == null && wantsWall && _waited.Add(outpost)) continue;
                    Populate(outpost, wall);
                }
            }
        }

        /// <summary>Saca a un defensor de su puesto para que pase a ser compañero.</summary>
        public bool Take(Ped ped)
        {
            foreach (var pair in _active)
                if (pair.Value.Remove(ped))
                {
                    _losses.TryGetValue(pair.Key.Name, out int lost);
                    _losses[pair.Key.Name] = lost + 1;
                    return true;
                }
            return false;
        }

        public void Clear()
        {
            foreach (var outpost in _active.Keys.ToList()) Dismiss(outpost);
            foreach (var blip in _blips.Where(b => b.Exists())) blip.Delete();
            _blips.Clear();
        }

        private void Populate(Outpost outpost, Scenario.Enclosure wall)
        {
            var group = new List<Ped>();
            int size = Size(outpost) - Lost(outpost);
            if (size <= 0 || !Spawn.Ground(outpost.Position, out var center)) return;
            // Los civiles viven donde se montó su campamento.
            if (!outpost.Military && Sites != null && !Sites.Find(outpost.Position, out center)) return;
            if (_saved.TryGetValue(outpost.Name, out var saved))
            {
                foreach (var actor in saved.Take(size))
                {
                    var ped = Actors.Create(actor);
                    if (ped == null) continue;
                    group.Add(Arm(ped, outpost.Military));
                    Actors.Restore(ped, actor);
                    if (outpost.Military) Stationed.Hold(ped);
                    else Patrol(ped, center);
                }
                if (group.Count == 0) return;
                _active[outpost] = group;
                _saved.Remove(outpost.Name);
                Diagnostics.StuckLog.Trace($"puestos: {outpost.Name} repuesto con {group.Count}/{saved.Count}");
                return;
            }
            var posts = wall == null ? new List<(Vector3 At, float Heading)>() : wall.GatePosts().ToList();
            for (int i = 0; i < size; i++)
            {
                bool posted = outpost.Military && i < posts.Count;
                // Los soldados sin entrada que guardar tienen su puesto fijo alrededor.
                double angle = i * System.Math.PI * 2 / size;
                var wanted = posted ? posts[i].At : !outpost.Military
                    ? Spawn.Around(center, 3f, OutpostSettings.PerimeterRadius - 3f)
                    : center + new GTA.Math.Vector3((float)System.Math.Cos(angle), (float)System.Math.Sin(angle), 0f)
                        * (OutpostSettings.PerimeterRadius * 0.75f);
                if (!Placement.Near(center, wanted, out var point)
                    || point.DistanceTo(Game.Player.Character.Position) < 10f) continue;
                var ped = outpost.Military ? Soldier(point) : World.CreateRandomPed(point);
                if (ped == null) continue;
                group.Add(Arm(ped, outpost.Military));
                if (posted) ped.Heading = posts[i].Heading;
                if (outpost.Military) Stationed.Hold(ped);
                else Patrol(ped, center);
            }
            // Sin suelo cargado todavía se reintenta en la siguiente pasada.
            if (group.Count > 0) _active[outpost] = group;
        }

        public static Ped Soldier(Vector3 point)
        {
            var model = new Model(Soldiers[Spawn.Next(0, Soldiers.Length)]);
            if (!model.IsValid || !model.Request(500)) return null;
            var ped = World.CreatePed(model, point);
            model.MarkAsNoLongerNeeded();
            return ped;
        }

        public Ped Arm(Ped ped, bool military)
        {
            ped.IsPersistent = true;
            ped.RelationshipGroup = _factions.Survivors;
            // Sin esto el jugador no puede golpear a quien tiene de su parte.
            Function.Call(Hash.SET_CAN_ATTACK_FRIENDLY, ped, true, false);
            if (military) Arsenal.Soldier(ped);
            else Arsenal.Civilian(ped, false);
            if (military) ped.Armor = 100;
            Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
            UltimoRefugio.Survivors.Tactics.Lively(ped);
            ped.Task.GuardCurrentPosition();
            return ped;
        }

        private static void Patrol(Ped ped, Vector3 around) =>
            Function.Call(Hash.TASK_WANDER_IN_AREA, ped, around.X, around.Y, ped.Position.Z,
                11f, 2f, 3f);

        private void Dismiss(Outpost outpost)
        {
            _losses[outpost.Name] = Lost(outpost);
            _saved[outpost.Name] = Living(_active[outpost]).ToList();
            foreach (var ped in _active[outpost].Where(p => p.Exists())) ped.Delete();
            _active.Remove(outpost);
            _waited.Remove(outpost);
        }
    }
}
