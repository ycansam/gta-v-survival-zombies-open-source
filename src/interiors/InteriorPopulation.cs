using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Infected;
using UltimoRefugio.Scenario;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Interiors
{
    /// <summary>Lo que espera dentro: unos pocos infectados quietos.</summary>
    internal sealed class InteriorPopulation
    {
        private const int RefillMs = 1200000, Tries = 25;
        private const float Spread = 6f, Clear = 4f;

        private readonly Horde _horde;
        private readonly Dictionary<InteriorSite, int> _filled = new Dictionary<InteriorSite, int>();

        public InteriorPopulation(Horde horde) => _horde = horde;

        /// <summary>Sitios ya poblados y segundos para repoblarse: al cargar no vuelven sus muertos.</summary>
        public string SaveLine => "interiores_pob=" + string.Join(",", _filled.Where(p => p.Value > Game.GameTime)
            .Select(p => p.Key.Name + ":" + (p.Value - Game.GameTime) / 1000));

        public void Restore(IEnumerable<string> entries)
        {
            _filled.Clear();
            foreach (var parts in entries.Select(e => e.Split(':')))
            {
                var site = InteriorSites.All.FirstOrDefault(s => s.Name == parts[0]);
                if (site != null && parts.Length == 2 && int.TryParse(parts[1], out int seconds))
                    _filled[site] = Game.GameTime + seconds * 1000;
            }
        }

        public void Fill(InteriorSite site)
        {
            if (_filled.TryGetValue(site, out int until) && Game.GameTime < until) return;
            _filled[site] = Game.GameTime + RefillMs;
            int increased = Config.DensitySettings.Increased(Config.DensitySettings.Reduced(site.Infected), Spawn.Range(0f, 1f));
            int wanted = Zones.Eased(increased, site.Inside);
            for (int i = 0, placed = 0; i < Tries && placed < wanted; i++)
                if (PlaceOne(site.Inside)) placed++;
        }

        /// <summary>Un infectado quieto dentro del interior que rodea el punto; falso si no hay sitio o no se encontró hueco.</summary>
        public bool PlaceOne(Vector3 inside)
        {
            if (!Pools.PedRoom) return false;
            int interior = Indoors.At(inside);
            var player = Game.Player.Character;
            var near = inside + new Vector3(Spawn.Range(-Spread, Spread), Spawn.Range(-Spread, Spread), 0f);
            var point = World.GetSafeCoordForPed(near, false, 16);
            if (point == Vector3.Zero && !Spawn.Ground(near, out point)) return false;
            if (Indoors.At(point) != interior || point.DistanceTo(player.Position) < Clear) return false;
            _horde.Add(World.CreateRandomPed(point), null, true);
            Pools.AddPed();
            return true;
        }
    }
}
