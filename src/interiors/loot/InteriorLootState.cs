using System.Collections.Generic;
using System.Linq;
using GTA;

namespace UltimoRefugio.Interiors.Loot
{
    /// <summary>Un interior con botín: ciclo de reaparición, cuándo acaba y qué objetos del plan ya se cogieron.</summary>
    internal sealed class InteriorLootEntry
    {
        public int Cycle, Until;
        public readonly HashSet<int> Taken = new HashSet<int>();
    }

    /// <summary>Lo que se guarda del botín de interiores: `interiores=clave:ciclo:segundos:1.4.7` (sin `,` ni `:` en la clave).</summary>
    internal sealed class InteriorLootState
    {
        private readonly Dictionary<string, InteriorLootEntry> _byKey = new Dictionary<string, InteriorLootEntry>();

        /// <summary>Entrada vigente de la clave; si su ciclo acabó pasa al siguiente (todo vuelve a salir).</summary>
        public InteriorLootEntry Enter(string key, int regenMs)
        {
            if (!_byKey.TryGetValue(key, out InteriorLootEntry entry)) _byKey[key] = entry = new InteriorLootEntry { Until = Game.GameTime + regenMs };
            else if (Game.GameTime >= entry.Until) Renew(entry, regenMs);
            return entry;
        }

        public void MarkTaken(string key, int index)
        {
            if (_byKey.TryGetValue(key, out InteriorLootEntry entry)) entry.Taken.Add(index);
        }

        public void Clear() => _byKey.Clear();

        public string SaveLine => "interiores=" + string.Join(",", _byKey.Select(p => Line(p.Key, p.Value)));

        public void Restore(IEnumerable<string> entries)
        {
            foreach (string[] f in entries.Select(e => e.Split(':')))
            {
                if (f.Length < 3 || !int.TryParse(f[1], out int cycle) || !int.TryParse(f[2], out int seconds)) continue;
                var entry = new InteriorLootEntry { Cycle = cycle, Until = Game.GameTime + seconds * 1000 };
                if (f.Length > 3)
                    foreach (string t in f[3].Split('.'))
                        if (int.TryParse(t, out int index)) entry.Taken.Add(index);
                _byKey[f[0]] = entry;
            }
        }

        private static void Renew(InteriorLootEntry entry, int regenMs)
        {
            entry.Cycle++;
            entry.Taken.Clear();
            entry.Until = Game.GameTime + regenMs;
        }

        private static string Line(string key, InteriorLootEntry e)
        {
            // Un ciclo ya acabado se guarda como el siguiente, vacío de cogidos.
            if (Game.GameTime >= e.Until) return $"{key}:{e.Cycle + 1}:{Config.InteriorLootSettings.RegenMs / 1000}:";
            return $"{key}:{e.Cycle}:{(e.Until - Game.GameTime) / 1000}:{string.Join(".", e.Taken)}";
        }
    }
}
