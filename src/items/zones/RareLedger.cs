using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Config;

namespace UltimoRefugio.Items
{
    /// <summary>Cuántos objetos valiosos ha dado cada zona en el periodo en curso.</summary>
    internal sealed class RareLedger
    {
        private readonly Func<int> _seconds;
        private readonly Dictionary<string, (int Count, int Until)> _zones = new Dictionary<string, (int, int)>();

        public RareLedger(Func<int> seconds) => _seconds = seconds;

        public static bool IsRare(ItemStack stack) => stack.Def.Rarity >= Rarity.Epic;

        /// <summary>Falso si la zona ya ha dado todo lo valioso que podía.</summary>
        public bool TryTake(string zone)
        {
            int now = _seconds();
            if (!_zones.TryGetValue(zone, out var e) || now >= e.Until) e = (0, now + BalanceSettings.RarePeriodSeconds);
            if (e.Count >= BalanceSettings.RarePerZone) return false;
            _zones[zone] = (e.Count + 1, e.Until);
            return true;
        }

        public string SaveLine => "raros=" + string.Join(",", _zones.Where(p => p.Value.Until > _seconds())
            .Select(p => $"{p.Key}:{p.Value.Count}:{p.Value.Until - _seconds()}"));

        public void Clear() => _zones.Clear();

        public void Load(IEnumerable<string> entries)
        {
            Clear();
            foreach (var f in entries.Select(e => e.Split(':')))
                if (f.Length == 3 && int.TryParse(f[1], out int count) && int.TryParse(f[2], out int left))
                    _zones[f[0]] = (count, _seconds() + left);
        }
    }
}
