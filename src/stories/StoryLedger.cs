using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Stories
{
    /// <summary>Piezas únicas ya entregadas en esta partida: cada una sale como mucho una vez.</summary>
    internal sealed class StoryLedger
    {
        public static readonly string[] Uniques = { "unique_medal", "unique_violin", "unique_compass" };
        private readonly HashSet<string> _given = new HashSet<string>();

        /// <summary>La siguiente pieza sin entregar, que queda anotada; nulo si ya salieron todas.</summary>
        public string Claim(int pick)
        {
            var left = Uniques.Where(u => !_given.Contains(u)).ToList();
            if (left.Count == 0) return null;
            string id = left[(pick & int.MaxValue) % left.Count];
            _given.Add(id);
            return id;
        }

        public string SaveLine => "unicos=" + string.Join(",", _given);
        public void Clear() => _given.Clear();

        public void Load(IEnumerable<string> entries)
        {
            _given.Clear();
            foreach (var id in entries.Where(Uniques.Contains)) _given.Add(id);
        }
    }
}
