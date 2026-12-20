using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using CodeWalker.GameFiles;

namespace MapPack
{
    /// <summary>Nombres de modelos (listas ObjectList.ini de Map Editor) y distancia de carga según el tamaño.</summary>
    internal sealed class Names
    {
        private static readonly string[] Plants = { "tree", "bush", "palm", "grass", "plant", "shrub", "hedge", "weed", "foliage", "veg", "cactus", "agave", "fern", "log", "reed" };
        private static readonly string[] Big = { "bld", "build", "warehouse", "shed", "container", "trailer", "tower", "bridge", "hangar", "house", "apt", "stadium", "platform", "crane", "silo", "ramp", "pylon", "billboard", "wall", "tank", "bus", "truck", "hw1", "cs_", "ap1_", "gas_" };
        private static readonly string[] Small = { "cone", "bin", "bottle", "can", "box", "bag", "barrel", "chair", "stool", "cup", "sign", "lamp", "bench", "tyre", "tire", "crate", "pallet", "pot", "phone", "sack", "trash", "rubbish", "debris", "litter", "plate", "ashtray", "cig", "paper", "book", "tool", "bucket", "cable", "pipe", "ladder" };

        private readonly Dictionary<uint, string> _byHash = new Dictionary<uint, string>();

        public void Load(string ini)
        {
            foreach (var line in File.ReadLines(ini))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                if (!long.TryParse(line.Substring(eq + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var h)) continue;
                _byHash[unchecked((uint)(int)h)] = line.Substring(0, eq).Trim().ToLowerInvariant();
            }
        }

        public string Name(uint hash) => _byHash.TryGetValue(hash, out var n) ? n : null;

        /// <summary>120 m objetos pequeños, 150 vegetación y desconocidos, 200 grandes.</summary>
        public float LodDist(uint hash)
        {
            string n = Name(hash);
            if (n == null) return 150f;
            if (Has(n, Plants)) return 150f;
            if (Has(n, Big)) return 200f;
            if (Has(n, Small)) return 120f;
            return 150f;
        }

        private static bool Has(string n, string[] keys)
        {
            foreach (var k in keys) if (n.Contains(k)) return true;
            return false;
        }
    }
}
