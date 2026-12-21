using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Rivals
{
    /// <summary>Los dos bandos: se odian entre sí, asaltan la fortaleza rival y con el jugador son neutrales.</summary>
    internal sealed class Strongholds
    {
        private const float RaidNear = 350f;
        private const int RaidMs = 240000, RaidSize = 6;

        private readonly Garrison[] _sides = StrongholdSettings.All.Select(s => new Garrison(s)).ToArray();
        private readonly Factions _factions;
        private readonly List<Ped> _raiders = new List<Ped>();
        private readonly bool[] _angry = new bool[2];
        private readonly List<Blip> _blips = new List<Blip>();
        private int _nextRaid;

        public Strongholds(Factions factions, Settlement.Towns towns)
        {
            _factions = factions;
            Towns = towns;
        }

        /// <summary>La ciudad que hay dentro de cada fortaleza.</summary>
        public Settlement.Towns Towns { get; }

        public IEnumerable<Ped> People => _sides.SelectMany(s => s.People).Concat(_raiders.Where(p => p.Exists())).Concat(Towns.People);

        /// <summary>Los guardias armados de cada bando, con lo que lanza cada uno.</summary>
        public IEnumerable<(Ped, WeaponHash)> Throwers => _sides.SelectMany((side, i) => side.People
            .Where(p => p.Armor > 0).Select(p => (p, i == 0 ? WeaponHash.Grenade : WeaponHash.Molotov)));

        public string SaveLine => "bandos=" + string.Join(",", _sides.Select(s => s.Fallen));

        public void Restore(IReadOnlyList<string> losses)
        {
            for (int i = 0; i < _sides.Length && i < losses.Count; i++)
                if (int.TryParse(losses[i], out int lost)) _sides[i].Losses = lost;
        }

        public void Mark()
        {
            for (int i = 0; i < _sides.Length; i++)
            {
                var blip = World.CreateBlip(_sides[i].Center);
                Diagnostics.Discovery.Track(blip, _sides[i].Center);
                blip.Sprite = BlipSprite.Safehouse;
                blip.Color = i == 0 ? BlipColor.Red : BlipColor.Purple;
                blip.Scale = 1.5f;
                blip.Name = _sides[i].Name;
                _blips.Add(blip);
            }
        }

        public void Update(Ped player)
        {
            for (int i = 0; i < _sides.Length; i++)
            {
                // La Guardia es hostil desde el principio, como un territorio de bandidos.
                if (!_angry[i] && StrongholdSettings.All[i].Army) { _angry[i] = true; _factions.Turn(i); }
                _sides[i].Update(player, _factions.Rival(i));
                Towns.Update(i, player, _factions.Rival(i));
                if (!_angry[i] && _sides[i].People.Concat(Towns.PeopleOf(i)).Any(p => Hurt(p, player))) Anger(i);
            }
            Raid(player);
        }

        public void Clear()
        {
            foreach (var side in _sides) side.Dismiss();
            Towns.Clear();
            foreach (var ped in _raiders.Where(p => p.Exists())) ped.Delete();
            _raiders.Clear();
            foreach (var blip in _blips.Where(b => b.Exists())) blip.Delete();
            _blips.Clear();
        }

        private static bool Hurt(Ped ped, Ped player) =>
            Function.Call<bool>(Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, ped, player, true);

        private void Anger(int side)
        {
            _angry[side] = true;
            _factions.Turn(side);
            Notification.Show($"~r~{_sides[side].Name}: ahora eres su enemigo.");
        }

        // Cada cierto tiempo, el otro bando ataca la fortaleza que tengas cerca.
        private void Raid(Ped player)
        {
            _raiders.RemoveAll(p => !p.Exists());
            // Dentro de un refugio no hay asaltos ni tiros.
            if (Config.SafeZones.Contains(player.Position))
            {
                foreach (var ped in _raiders.Where(p => !p.IsOnScreen).ToList())
                {
                    ped.Delete();
                    _raiders.Remove(ped);
                }
                _nextRaid = Game.GameTime + RaidMs / 2;
                return;
            }
            foreach (var dead in _raiders.Where(p => p.IsDead).ToList())
            {
                dead.MarkAsNoLongerNeeded();
                _raiders.Remove(dead);
            }
            int target = System.Array.FindIndex(_sides, s => s.Center.DistanceTo(player.Position) < RaidNear);
            if (target < 0 || Game.GameTime < _nextRaid) return;
            if (_nextRaid == 0 || _raiders.Count > 0)
            {
                _nextRaid = Game.GameTime + RaidMs / 2;
                return;
            }
            var goal = _sides[target].Center;
            if (!Spawn.Road(Spawn.Around(goal, 200f, 280f), out var road, out _)
                || !Spawn.Unseen(road, player.Position, 170f, 260f) || SafeZones.Contains(road)) return;
            _nextRaid = Game.GameTime + RaidMs;
            int attacker = 1 - target;
            for (int i = 0; i < RaidSize; i++)
            {
                var ped = _sides[attacker].Recruit(road + new Vector3(i % 3 * 1.5f, i / 3 * 1.5f, 0f), _factions.Rival(attacker), true);
                if (ped == null) continue;
                _raiders.Add(ped);
                Function.Call(Hash.TASK_GO_TO_COORD_WHILE_AIMING_AT_COORD, ped, goal.X, goal.Y, goal.Z,
                    goal.X, goal.Y, goal.Z, 2f, false, 2f, 4f, true, 0, false, Game.GenerateHash("FIRING_PATTERN_FULL_AUTO"));
            }
            Notification.Show($"Disparos: asaltan {_sides[target].Name}.");
        }
    }
}
