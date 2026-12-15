using System.Collections.Generic;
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

        public void Fill(InteriorSite site)
        {
            if (_filled.TryGetValue(site, out int until) && Game.GameTime < until) return;
            _filled[site] = Game.GameTime + RefillMs;
            int interior = Indoors.At(site.Inside), placed = 0;
            var player = Game.Player.Character;
            for (int i = 0; i < Tries && placed < site.Infected && Pools.PedRoom; i++)
            {
                var near = site.Inside + new Vector3(Spawn.Range(-Spread, Spread), Spawn.Range(-Spread, Spread), 0f);
                var point = World.GetSafeCoordForPed(near, false, 16);
                if (point == Vector3.Zero && !Spawn.Ground(near, out point)) continue;
                if (Indoors.At(point) != interior || point.DistanceTo(player.Position) < Clear) continue;
                _horde.Add(World.CreateRandomPed(point), null, true);
                Pools.AddPed();
                placed++;
            }
        }
    }
}
