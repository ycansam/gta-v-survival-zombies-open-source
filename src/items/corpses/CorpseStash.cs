using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Items
{
    /// <summary>Lo que lleva cada cadáver: sacarlo lo vacía y solo vuelve lo que se devuelve.</summary>
    internal sealed class CorpseStash<T>
    {
        private readonly Dictionary<int, List<T>> _loot = new Dictionary<int, List<T>>();

        public IEnumerable<int> Handles => _loot.Keys.ToList();

        public List<T> Take(int handle)
        {
            if (!_loot.TryGetValue(handle, out var list)) return new List<T>();
            _loot.Remove(handle);
            return list;
        }

        public IReadOnlyList<T> Peek(int handle) => _loot.TryGetValue(handle, out var list) ? list : new List<T>();

        public void Store(int handle, IEnumerable<T> rest)
        {
            var list = rest.ToList();
            if (list.Count > 0) _loot[handle] = list;
        }

        public void Forget(int handle) => _loot.Remove(handle);
        public void Clear() => _loot.Clear();
    }
}
