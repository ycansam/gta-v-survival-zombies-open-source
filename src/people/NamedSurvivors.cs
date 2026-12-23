using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.People
{
    /// <summary>Coloca a los personajes en su sitio y dice con quién se puede hablar.</summary>
    internal sealed class NamedSurvivors
    {
        private const float TalkRadius = 2.8f;
        private static readonly string[] Idle =
        {
            "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_HANG_OUT_STREET", "WORLD_HUMAN_CLIPBOARD",
            "WORLD_HUMAN_GUARD_STAND", "WORLD_HUMAN_AA_COFFEE", "WORLD_HUMAN_STAND_MOBILE",
        };

        private readonly Dictionary<Person, Ped> _present = new Dictionary<Person, Ped>();
        private readonly HashSet<Person> _dead = new HashSet<Person>();
        private readonly List<Blip> _blips = new List<Blip>();
        private readonly Factions _factions;

        public NamedSurvivors(Factions factions) => _factions = factions;

        public IEnumerable<Ped> Peds => _present.Values;

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private readonly Dictionary<string, (Vector3 At, int Health)> _last = new Dictionary<string, (Vector3, int)>();

        /// <summary>Dónde está y cómo se encuentra cada personaje; salud 0 significa muerto.</summary>
        public string SaveLine
        {
            get
            {
                foreach (var pair in _present)
                    if (pair.Value.Exists() && !pair.Value.IsDead) _last[pair.Key.Name] = (pair.Value.Position, pair.Value.Health);
                var alive = _last.Where(p => !_dead.Any(d => d.Name == p.Key)).Select(p => string.Format(Invariant,
                    "{0}|{1};{2};{3}|{4}", p.Key, p.Value.At.X, p.Value.At.Y, p.Value.At.Z, p.Value.Health));
                return "people=" + string.Join(",", alive.Concat(_dead.Select(d => $"{d.Name}|0;0;0|0")));
            }
        }

        public void Restore(IEnumerable<string> entries)
        {
            foreach (var parts in entries.Select(e => e.Split('|', ';')))
            {
                if (parts.Length != 5 || !float.TryParse(parts[1], NumberStyles.Float, Invariant, out float x)
                    || !float.TryParse(parts[2], NumberStyles.Float, Invariant, out float y)
                    || !float.TryParse(parts[3], NumberStyles.Float, Invariant, out float z)
                    || !int.TryParse(parts[4], out int health)) continue;
                var person = Cast.All.FirstOrDefault(p => p.Name == parts[0]);
                if (person == null) continue;
                if (health <= 0) _dead.Add(person);
                else _last[person.Name] = (new Vector3(x, y, z), health);
            }
        }

        public IEnumerable<Ped> Soldiers => _present.Where(p => Ranks.Any(r => p.Key.Name.StartsWith(r)))
            .Select(p => p.Value);

        /// <summary>Los que no son del ejército.</summary>
        public IEnumerable<Ped> Civilians => _present.Where(p => !Ranks.Any(r => p.Key.Name.StartsWith(r)))
            .Select(p => p.Value);

        private static readonly string[] Ranks = { "Sargent", "Cabo", "Teniente", "Soldado", "Capitan" };

        public void Mark()
        {
            foreach (var person in Cast.All)
            {
                var blip = World.CreateBlip(person.Home);
                blip.Sprite = BlipSprite.Friend;
                blip.Color = BlipColor.White;
                blip.Name = person.Name;
                blip.IsShortRange = true;
                _blips.Add(blip);
            }
        }

        public void Update(Ped player)
        {
            foreach (var person in Cast.All)
            {
                float distance = person.Home.DistanceTo(player.Position);
                if (!_present.TryGetValue(person, out var ped))
                {
                    if (distance < OutpostSettings.PeopleRadius && !_dead.Contains(person)) Place(person);
                    continue;
                }
                if (ped.Exists() && ped.IsDead) _dead.Add(person);
                if (ped.Exists() && !ped.IsDead && (distance <= WorldSettings.SceneLoadRadius || ped.IsOnScreen)) continue;
                if (ped.Exists() && ped.IsDead) Spawning.Leftovers.Keep(ped);
                else
                {
                    if (ped.Exists()) ped.MarkAsNoLongerNeeded();
                    if (ped.Exists() && !ped.IsDead) ped.Delete();
                }
                _present.Remove(person);
            }
        }

        /// <summary>El personaje al alcance de la mano, si no está en plena pelea.</summary>
        public (Person Person, Ped Ped)? InReach(Ped player)
        {
            if (player.IsInVehicle()) return null;
            foreach (var pair in _present)
                if (pair.Value.Exists() && !pair.Value.IsDead && !pair.Value.IsInCombat
                    && pair.Value.Position.DistanceTo(player.Position) < TalkRadius)
                    return (pair.Key, pair.Value);
            return null;
        }

        public void Clear()
        {
            foreach (var ped in _present.Values.Where(p => p.Exists())) ped.Delete();
            _present.Clear();
            foreach (var blip in _blips.Where(b => b.Exists())) blip.Delete();
            _blips.Clear();
        }

        /// <summary>Esperan haciendo algo, no de pie como estatuas.</summary>
        public static void Relax(Ped ped) => Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped,
            Idle[System.Math.Abs(ped.Handle) % Idle.Length], 0, true);

        private void Place(Person person)
        {
            bool known = _last.TryGetValue(person.Name, out var last);
            var point = known ? last.At : World.GetSafeCoordForPed(person.Home, false, 16);
            if (point == Vector3.Zero) point = person.Home;
            if (!Spawn.Ground(point, out point) || !known && point.DistanceTo(Game.Player.Character.Position) < 8f) return;
            var model = new Model(person.Model);
            if (!model.IsValid || !model.Request(500)) return;
            var ped = World.CreatePed(model, point);
            model.MarkAsNoLongerNeeded();
            if (ped == null) return;
            ped.IsPersistent = true;
            ped.RelationshipGroup = _factions.Survivors;
            // Son parte de la historia: aguantan más que un superviviente cualquiera.
            ped.MaxHealth = 800;
            ped.Health = known ? last.Health : 800;
            ped.Armor = 100;
            Arsenal.Give(ped, person.Weapon, 600, true);
            Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, true);
            UltimoRefugio.Survivors.Tactics.Lively(ped);
            Relax(ped);
            _present[person] = ped;
        }
    }
}
