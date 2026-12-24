using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UltimoRefugio.Items;

namespace UltimoRefugio.Containers
{
    /// <summary>
    /// Contenido de cada mueble. Sale de la semilla, la clave y el ciclo, así que es siempre el mismo;
    /// solo se guardan los que el jugador ha cambiado.
    /// </summary>
    internal sealed class ContainerStore
    {
        private const int MaxModified = 250;
        private const string Prefix = "cont:";
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private readonly Func<int> _seed;
        private readonly Dictionary<string, (int Cycle, SlotInventory Box, int Stamp)> _boxes =
            new Dictionary<string, (int, SlotInventory, int)>();
        private readonly HashSet<string> _modified = new HashSet<string>();
        private int _stamp;

        public ContainerStore(Func<int> seed) => _seed = seed;

        /// <summary>Ya registrado en este ciclo.</summary>
        public bool Visited(string key, int cycle) => _boxes.TryGetValue(key, out var e) && e.Cycle == cycle;

        public bool IsEmpty(string key, int cycle) => Visited(key, cycle) && _boxes[key].Box.Weight <= 0f;

        public SlotInventory Get(string key, int cycle, ContainerKind kind, LootPlace place, float quality)
        {
            if (_boxes.TryGetValue(key, out var entry) && entry.Cycle == cycle) return entry.Box;
            var box = Generate(key, cycle, kind, place, quality);
            _boxes[key] = (cycle, box, ++_stamp);
            _modified.Remove(key);
            return box;
        }

        public void MarkModified(string key)
        {
            if (!_boxes.TryGetValue(key, out var entry)) return;
            _boxes[key] = (entry.Cycle, entry.Box, ++_stamp);
            _modified.Add(key);
            while (_modified.Count > MaxModified)
            {
                string oldest = _modified.OrderBy(k => _boxes[k].Stamp).First();
                _modified.Remove(oldest);
                _boxes.Remove(oldest);
            }
        }

        public IEnumerable<string> SaveLines => _modified.Select(key =>
        {
            var (cycle, box, _) = _boxes[key];
            return Prefix + key + "=" + cycle.ToString(Invariant) + ";" + box.Size + ";" + box.MaxWeight.ToString("0.##", Invariant) + ";"
                + string.Join(",", ItemSerializer.WriteAll(box));
        }).ToList();

        public void Clear()
        {
            _boxes.Clear();
            _modified.Clear();
        }

        public void Load(Dictionary<string, string> data)
        {
            Clear();
            foreach (var pair in data.Where(p => p.Key.StartsWith(Prefix, StringComparison.Ordinal)))
            {
                var f = pair.Value.Split(new[] { ';' }, 4);
                if (f.Length < 4 || !int.TryParse(f[0], out int cycle) || !int.TryParse(f[1], out int size) || size <= 0 || size > 64
                    || !float.TryParse(f[2], NumberStyles.Float, Invariant, out float kg)) continue;
                var box = new SlotInventory(size, kg);
                foreach (var text in f[3].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    if (ItemSerializer.Read(text) is ItemStack stack) box.TryAdd(stack);
                string key = pair.Key.Substring(Prefix.Length);
                _boxes[key] = (cycle, box, ++_stamp);
                _modified.Add(key);
            }
        }

        private SlotInventory Generate(string key, int cycle, ContainerKind kind, LootPlace place, float quality)
        {
            var profile = ContainerProfile.Of(kind);
            uint hash = 2166136261;
            foreach (char c in key) hash = unchecked((hash ^ c) * 16777619);
            var random = new Random(unchecked(_seed() ^ (int)hash ^ cycle * 40503));
            var box = new SlotInventory(profile.Slots, profile.Kg);
            if (random.NextDouble() < profile.Empty * Config.LootTuning.Get("vacios") * Config.LootTuning.Get("vacio_", kind)) return box;
            // En armarios y taquillas a veces está el equipo entero de alguien.
            if ((kind == ContainerKind.Wardrobe || kind == ContainerKind.Locker)
                && random.NextDouble() < ClothingSets.Chance * Config.LootTuning.Get("conjuntos"))
                foreach (var id in ClothingSets.Of(place)) box.TryAdd(new ItemStack(ItemCatalog.Get(id)));
            var roller = new LootRoller(random.NextDouble);
            float q = Math.Max(0f, Math.Min(1f, quality + profile.QualityBonus));
            int rolls = Config.LootTuning.Rolls(1 + random.Next(profile.MaxRolls));
            int rare = 0;
            for (int i = 0; i < rolls; i++)
                if (roller.Roll(profile.Place ?? place, profile.Factor, q) is ItemStack stack
                    && (!RareLedger.IsRare(stack) || rare++ < Config.BalanceSettings.RarePerContainer)) box.TryAdd(stack);
            return box;
        }
    }
}
