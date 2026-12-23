using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Events
{
    /// <summary>Qué criadores de cada nido han muerto. Es lo que se guarda: «sitio:máscara».</summary>
    internal sealed class BreederLedger
    {
        private readonly Dictionary<int, int> _dead = new Dictionary<int, int>();

        public bool IsDead(int site, int slot) => _dead.TryGetValue(site, out int mask) && (mask >> slot & 1) == 1;

        public void Kill(int site, int slot)
        {
            _dead.TryGetValue(site, out int mask);
            _dead[site] = mask | 1 << slot;
        }

        public void Forget(int site) => _dead.Remove(site);

        public void Clear() => _dead.Clear();

        public string SaveLine => "nestbreeders=" + string.Join(",", _dead.Select(p => p.Key + ":" + p.Value));

        public void Load(IEnumerable<string> entries)
        {
            _dead.Clear();
            foreach (var entry in entries)
            {
                var parts = entry.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[0], out int site) && int.TryParse(parts[1], out int mask)) _dead[site] = mask;
            }
        }
    }
}
