using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Infected;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>
    /// Oleadas y guardias de una misión. Los infectados entran en la horda y se comportan como siempre:
    /// solo se les hace oír al jugador.
    /// </summary>
    internal sealed class HostileGroups
    {
        private const float SpawnAt = 170f, GuardRange = 90f;
        private const int NoiseEveryMs = 7000, ReportMs = 10000;

        private sealed class Group
        {
            public string Id;
            public bool Guards;
            public Vector3 At;
            public int Pending, Total;
            public float Radius;
            public readonly List<Ped> Peds = new List<Ped>();
        }

        private readonly List<Group> _groups = new List<Group>();
        private readonly Horde _horde;
        private readonly NoiseSense _noise;
        private readonly Factions _factions;
        private readonly PedModels _models = new PedModels();
        private int _nextNoise, _nextReport;

        public HostileGroups(Horde horde, NoiseSense noise, Factions factions)
        {
            _horde = horde;
            _noise = noise;
            _factions = factions;
            _models.Preload();
        }

        public void Add(string id, bool guards, Spot at, int count, float radius) =>
            _groups.Add(new Group { Id = id, Guards = guards, At = CastDirector.Vec(at), Pending = count, Total = count, Radius = radius });

        public void Capture(ResumeMark mark)
        {
            foreach (var group in _groups)
                mark.Hostiles.Add(new HostileMark
                {
                    Id = group.Id, Guards = group.Guards, At = new Spot(group.At.X, group.At.Y, group.At.Z), Radius = group.Radius,
                    Count = group.Pending + group.Peds.Count(p => p.Exists() && !p.IsDead)
                });
        }

        public bool Cleared(string id)
        {
            Report(id);
            return _groups.Where(g => g.Id == id).All(g => g.Pending == 0 && g.Peds.All(p => !p.Exists() || p.IsDead));
        }

        // Cada diez segundos mientras un objetivo pregunta por el grupo.
        private void Report(string id)
        {
            if (Game.GameTime < _nextReport) return;
            _nextReport = Game.GameTime + ReportMs;
            var alive = _groups.Where(g => g.Id == id).SelectMany(g => g.Peds).Where(p => p.Exists() && !p.IsDead).ToList();
            float near = alive.Count == 0 ? 0f : alive.Min(p => p.Position.DistanceTo(Game.Player.Character.Position));
            Diagnostics.StuckLog.Trace($"campaña: grupo {id} vivos={alive.Count} más cercano a {near:0} m");
        }

        /// <summary>Los da por abatidos, también a los que faltaban por aparecer.</summary>
        public void Kill(string id)
        {
            foreach (var group in _groups.Where(g => g.Id == id))
            {
                group.Pending = 0;
                foreach (var ped in group.Peds)
                    if (ped.Exists() && !ped.IsDead) ped.Kill();
            }
        }

        public void Update(Ped player)
        {
            bool alive = false;
            foreach (var group in _groups)
            {
                if (group.Pending > 0 && player.Position.DistanceTo(group.At) < SpawnAt) Create(group, player);
                alive |= !group.Guards && group.Peds.Any(p => p.Exists() && !p.IsDead && p.Position.DistanceTo(player.Position) < 90f);
            }
            if (!alive || Game.GameTime < _nextNoise) return;
            _nextNoise = Game.GameTime + NoiseEveryMs;
            _noise.Emit(player.Position, NoiseSettings.Scream, true);
        }

        // De uno en uno, para no dar un tirón.
        private void Create(Group group, Ped player)
        {
            var point = CastDirector.Snap(Spawn.Around(group.At, 0f, group.Radius));
            if (point.DistanceTo(player.Position) < 8f || !Pools.PedRoom) return;
            Ped ped;
            if (group.Guards)
            {
                var model = new Model(CastModels.Of(Role.Guard));
                if (!model.Request(1000)) return;
                ped = World.CreatePed(model, point);
                model.MarkAsNoLongerNeeded();
            }
            else ped = _models.Create(point);
            if (ped == null) return;
            Pools.AddPed();
            group.Pending--;
            group.Peds.Add(ped);
            Diagnostics.StuckLog.Trace($"campaña: grupo {group.Id} creado {group.Total - group.Pending}/{group.Total}");
            ped.IsPersistent = true;
            if (group.Guards) Arm(ped);
            else _horde.Add(ped, null, false).External = true;
        }

        private void Arm(Ped guard)
        {
            guard.RelationshipGroup = _factions.Bandits;
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, guard, 46, true);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, guard, 2, true);
            guard.Weapons.Give(Spawn.Next(0, 3) == 0 ? WeaponHash.MicroSMG : WeaponHash.Pistol, 200, true, true);
            guard.Accuracy = 20;
            Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, guard, GuardRange, 0);
            var blip = guard.AddBlip();
            blip.Color = BlipColor.Red;
            blip.Scale = 0.6f;
        }

        public void Clear()
        {
            foreach (var guard in _groups.Where(g => g.Guards).SelectMany(g => g.Peds))
                if (guard.Exists()) guard.AttachedBlip?.Delete();
            // Los infectados siguen en la horda, que es quien los gestiona.
            foreach (var guard in _groups.Where(g => g.Guards).SelectMany(g => g.Peds))
                if (guard.Exists()) Leftovers.Keep(guard);
            _groups.Clear();
        }
    }
}
