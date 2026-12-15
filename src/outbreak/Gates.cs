using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Scenario
{
    /// <summary>Barreras de los controles: se abren al acercarte salvo que vayan a por ti.</summary>
    internal sealed class Gates
    {
        private const string Boom = "prop_sec_barrier_ld_01a";
        private const float OpenAt = 18f;
        private readonly Dictionary<Outpost, List<Prop>> _closed = new Dictionary<Outpost, List<Prop>>();

        public void Update(Ped player, bool hostile, IEnumerable<GTA.Math.Vector3> trucks)
        {
            foreach (var outpost in OutpostSettings.All.Where(o => o.Checkpoint))
            {
                float distance = outpost.Position.DistanceTo(player.Position);
                bool shut = distance < WorldSettings.SceneLoadRadius && (hostile || distance > OpenAt)
                    // A los transportes se les abre.
                    && !trucks.Any(t => t.DistanceTo(outpost.Position) < 40f);
                if (shut && !_closed.ContainsKey(outpost)) Close(outpost);
                else if (!shut && _closed.ContainsKey(outpost)) Open(outpost);
            }
        }

        public void Clear()
        {
            foreach (var outpost in _closed.Keys.ToList()) Open(outpost);
        }

        private void Close(Outpost outpost)
        {
            if (!Spawn.Road(outpost.Position, out var road, out float heading)) return;
            var across = Roads.Across(heading);
            var props = new[] { -3f, 3f }.Select(side => Spawn.Prop(Boom, road + across * side, heading))
                .Where(p => p != null).ToList();
            if (props.Count > 0) _closed[outpost] = props;
        }

        private void Open(Outpost outpost)
        {
            foreach (var prop in _closed[outpost].Where(p => p.Exists())) prop.Delete();
            _closed.Remove(outpost);
        }
    }
}
