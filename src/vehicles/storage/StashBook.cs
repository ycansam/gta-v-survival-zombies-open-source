using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UltimoRefugio.Items;

namespace UltimoRefugio.Vehicles
{
    /// <summary>
    /// Contenedores de los coches ya generados: cuáles se han cambiado, su guardado y el cambio de clave cuando
    /// el coche se mueve. Sin motor de juego, para poder comprobar que nada se regenera ni se duplica.
    /// </summary>
    internal sealed class StashBook
    {
        public const int MaxModified = 300;
        private const string Prefix = "stash:";
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private readonly Func<string> _pinned;
        private readonly Dictionary<string, SlotInventory> _boxes = new Dictionary<string, SlotInventory>();
        // Contenedores cambiados y cuándo (orden de uso, para descartar los más antiguos).
        private readonly Dictionary<string, int> _modified = new Dictionary<string, int>();
        private readonly HashSet<string> _visited = new HashSet<string>();
        private int _stamp;

        /// <param name="pinned">Coche cuyos cambios no se olvidan nunca (el personal).</param>
        public StashBook(Func<string> pinned) => _pinned = pinned;

        public bool TryGet(string key, out SlotInventory box) => _boxes.TryGetValue(key, out box);
        public void Add(string key, SlotInventory box) => _boxes[key] = box;
        /// <summary>Verdadero la primera vez en la sesión.</summary>
        public bool Visit(string key) => _visited.Add(key);
        public bool Seen(string key) => _visited.Contains(key) || _modified.ContainsKey(key);

        public void MarkModified(string key)
        {
            if (!_boxes.ContainsKey(key)) return;
            _modified[key] = ++_stamp;
            Trim();
        }

        public void Move(string from, string to)
        {
            if (_visited.Contains(from)) _visited.Add(to);
            if (!_boxes.TryGetValue(from, out var box) || _boxes.ContainsKey(to)) return;
            _boxes.Remove(from);
            _boxes[to] = box;
            if (_modified.Remove(from)) _modified[to] = ++_stamp;
        }

        public List<string> SaveLines() => _modified.Keys.Where(_boxes.ContainsKey).Select(key =>
        {
            var box = _boxes[key];
            return Prefix + key + "=" + box.Size + ";" + box.MaxWeight.ToString("0.##", Invariant) + ";"
                + string.Join(",", ItemSerializer.WriteAll(box));
        }).ToList();

        /// <summary>Lee los contenedores guardados; las partidas antiguas no tienen ninguno.</summary>
        public void Load(Dictionary<string, string> data)
        {
            _boxes.Clear();
            _modified.Clear();
            _visited.Clear();
            foreach (var pair in data.Where(p => p.Key.StartsWith(Prefix, StringComparison.Ordinal)))
            {
                var parts = pair.Value.Split(new[] { ';' }, 3);
                if (parts.Length < 2 || !int.TryParse(parts[0], out int size) || size <= 0 || size > 64
                    || !float.TryParse(parts[1], NumberStyles.Float, Invariant, out float kg)) continue;
                var box = new SlotInventory(size, kg);
                if (parts.Length == 3)
                    foreach (var text in parts[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var stack = ItemSerializer.Read(text);
                        if (stack != null) box.TryAdd(stack);
                    }
                string key = pair.Key.Substring(Prefix.Length);
                _boxes[key] = box;
                _modified[key] = ++_stamp;
            }
        }

        private void Trim()
        {
            string mine = _pinned();
            while (_modified.Count > MaxModified)
            {
                var oldest = _modified.Where(p => mine == null || !p.Key.StartsWith(mine + ":", StringComparison.Ordinal))
                    .OrderBy(p => p.Value).Select(p => p.Key).FirstOrDefault();
                if (oldest == null) return;
                _modified.Remove(oldest);
                _boxes.Remove(oldest);
            }
        }
    }
}
