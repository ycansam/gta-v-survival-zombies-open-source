using System.Collections.Generic;
using System.Linq;
using GTA;

namespace UltimoRefugio.Saves.Roster
{
    /// <summary>Vecinos, tenderos y vigilantes con puesto fijo que han muerto: no vuelven a salir.</summary>
    internal static class Fallen
    {
        private static readonly HashSet<string> Dead = new HashSet<string>();
        private static readonly Dictionary<string, Ped> Watched = new Dictionary<string, Ped>();

        public static int Count => Dead.Count;

        public static bool Has(string id) => Dead.Contains(id);

        public static void Watch(Ped ped, string id) => Watched[id] = ped;

        public static void Scan()
        {
            foreach (var pair in Watched.Where(p => p.Value.Exists() && p.Value.IsDead).ToList())
            {
                Dead.Add(pair.Key);
                Watched.Remove(pair.Key);
            }
        }

        public static void Restore(IEnumerable<string> ids)
        {
            Watched.Clear();
            Dead.Clear();
            foreach (var id in ids) Dead.Add(id);
        }

        public static string SaveLine => "fallen=" + string.Join(",", Dead);
    }
}
