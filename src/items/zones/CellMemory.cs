using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Config;

namespace UltimoRefugio.Items
{
    /// <summary>Celdas del mundo ya repartidas, cuándo se reponen y cuántas veces lo han hecho.</summary>
    internal sealed class CellMemory
    {
        private readonly Func<int> _seconds;
        private readonly Dictionary<string, (int Until, int Cycle)> _cells = new Dictionary<string, (int, int)>();

        public CellMemory(Func<int> seconds) => _seconds = seconds;

        public int Count => _cells.Count;

        /// <summary>Verdadero si toca repartir ahora; <paramref name="cycle"/> es 0 la primera vez.</summary>
        public bool Claim(string key, out int cycle)
        {
            cycle = 0;
            if (_cells.TryGetValue(key, out var e))
            {
                if (_seconds() < e.Until) return false;
                cycle = e.Cycle + 1;
            }
            _cells[key] = (_seconds() + (int)(BalanceSettings.CellRegenSeconds * LootTuning.Get("reposicion")), cycle);
            return true;
        }

        public bool Known(string key) => _cells.ContainsKey(key);

        public string SaveLine => "cells=" + string.Join(",", _cells.Select(p => $"{p.Key}:{Math.Max(0, p.Value.Until - _seconds())}:{p.Value.Cycle}"));

        /// <summary>Una clave sola es de una partida antigua: se repone tras un periodo completo.</summary>
        public void Load(IEnumerable<string> entries)
        {
            _cells.Clear();
            foreach (var f in entries.Select(e => e.Split(':')).Where(f => f[0].Length > 0))
            {
                int left = f.Length > 1 && int.TryParse(f[1], out int l) ? l : BalanceSettings.CellRegenSeconds;
                int cycle = f.Length > 2 && int.TryParse(f[2], out int c) ? c : 0;
                _cells[f[0]] = (_seconds() + left, cycle);
            }
        }
    }
}
