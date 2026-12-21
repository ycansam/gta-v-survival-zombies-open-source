using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Camps;
using UltimoRefugio.Config;
using UltimoRefugio.Resources;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Rivals.Settlement
{
    /// <summary>Las dos ciudades: cuándo se levantan y qué se puede hacer en ellas.</summary>
    internal sealed class Towns
    {
        private const float StallReach = 2f, MarketDrift = 35f;

        private readonly TradeMenu _trade;
        private readonly Func<IEnumerable<Vector3>> _markets;
        private readonly Func<IEnumerable<Enclosure>> _enclosures;
        private readonly string _reportPath;
        private readonly Town[] _towns;
        private readonly TownMemory _memory;
        private readonly PlazaSite _plazaSite;
        private readonly List<string> _report = new List<string>();

        public Towns(TradeMenu trade, Inventory inventory, Func<IEnumerable<Vector3>> markets,
            Func<IEnumerable<Enclosure>> enclosures, string reportPath, Action<Vector3, Vector3> plazaMoved = null)
        {
            _trade = trade;
            _markets = markets;
            _enclosures = enclosures;
            _reportPath = reportPath;
            _memory = new TownMemory(Path.Combine(Path.GetDirectoryName(reportPath), "ciudades.txt"));
            _towns = StrongholdSettings.All
                .Select(s => new Town(s, new Leader(LeaderProfile.For(s.Army), inventory))).ToArray();
            // La Plaza no se construye hasta que se sabe dónde está; si se mueve, se tira lo levantado.
            _plazaSite = new PlazaSite(Path.Combine(Path.GetDirectoryName(reportPath), "plaza.txt"), StrongholdSettings.All[0],
                (from, to) =>
                {
                    _towns[0].Demolish();
                    plazaMoved?.Invoke(from, to);
                });
        }

        public IEnumerable<Ped> People => _towns.SelectMany(t => t.People);
        public IEnumerable<Ped> Townsfolk => _towns.Where(t => !t.Army).SelectMany(t => t.Townsfolk);
        public IEnumerable<Ped> Escorts => _towns.SelectMany(t => t.Escorts);
        public IEnumerable<Ped> PeopleOf(int side) => _towns[side].People;
        public IEnumerable<(Prop Tower, bool Military)> Lookouts =>
            _towns.SelectMany(t => t.Lookouts.Select(p => (p, t.Army)));

        public void Glow(Ped player)
        {
            foreach (var town in _towns) town.Glow(player);
        }

        public void Update(int side, Ped player, RelationshipGroup group)
        {
            if (side == 0) _plazaSite.Update(player.Position);
            var town = _towns[side];
            if (side == 0 && !_plazaSite.Locked) return;
            float distance = town.Center.DistanceTo(player.Position);
            if (!town.Started && distance < OutpostSettings.PeopleRadius) Begin(town, side, group);
            else if (town.Started && distance > StrongholdSettings.Forget) town.Demolish();
            town.Update();
        }

        public string Prompt(Ped player)
        {
            var leader = _towns.Where(t => !t.Army).Select(t => t.Leader).FirstOrDefault(l => l.InReach(player));
            if (leader != null) return leader.Prompt;
            if (StallAt(player) == null) return null;
            return Night.Is ? "Están durmiendo; vuelve por la mañana" : "Pulsa ~INPUT_CONTEXT~ para comerciar";
        }

        public bool Use(Ped player)
        {
            var leader = _towns.Where(t => !t.Army).Select(t => t.Leader).FirstOrDefault(l => l.InReach(player));
            if (leader != null)
            {
                leader.Talk(player);
                return true;
            }
            if (!(StallAt(player) is var (kind, front))) return false;
            if (!Night.Is) _trade.Open(kind, front);
            return true;
        }

        public void Clear()
        {
            foreach (var town in _towns) town.Demolish();
        }

        private (Stall Kind, Vector3 Front)? StallAt(Ped player) => player.IsInVehicle() ? null
                        : _towns.Where(t => !t.Army).SelectMany(t => t.Stalls).Where(s => s.Front.DistanceTo2D(player.Position) < StallReach)
                .Cast<(Stall, Vector3)?>().FirstOrDefault();

        // Espera a que estén el muro y el mercado: la ciudad se traza a partir de ellos.
        private void Begin(Town town, int side, RelationshipGroup group)
        {
            var wall = _enclosures().FirstOrDefault(e => e.Center.DistanceTo2D(town.Center) < 1f
                && e.Radius >= StrongholdSettings.Radius);
            var market = _markets().Where(m => m.DistanceTo2D(town.Center) < MarketDrift)
                .Cast<Vector3?>().FirstOrDefault();
            if (wall == null || market == null || !Spawn.Ground(town.Center, out var ground)) return;
            _report.RemoveAll(l => l.StartsWith(side + "|"));
            var frame = new TownFrame(ground, wall.Facing, market.Value);
            Note($"{side}|0|sitio|desnivel {Slope(ground):0.0} m");
            // Nada pisa los contenedores de los tiradores de la muralla.
            var blocked = wall.TowerSpots().Select(p => Footprint.Box(frame.Local(p), 3.6f, 3.6f, 0f)).ToList();
            town.Begin(frame, group, line => Note($"{side}|{line}"), blocked, _memory);
        }

        private static float Slope(Vector3 center)
        {
            float low = center.Z, high = center.Z;
            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI / 4;
                var at = center + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * 45f;
                if (!Spawn.Ground(at, out var ground)) continue;
                low = Math.Min(low, ground.Z);
                high = Math.Max(high, ground.Z);
            }
            return high - low;
        }

        // Qué se pudo levantar y qué no, para ajustar el plano.
        private void Note(string line)
        {
            _report.Add(line);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_reportPath));
                File.WriteAllLines(_reportPath, _report.ToArray());
            }
            catch (IOException) { }
        }
    }
}
