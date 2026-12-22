using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Math;
using UltimoRefugio.Interiors.Loot;

namespace UltimoRefugio.Enterables
{
    /// <summary>
    /// Puntos de suelo de las habitaciones de un interior (filas R de mlo.txt colocadas con la fila I de su instancia).
    /// La instancia es la cuyo ymap coincide con un IPL del interior o, si no, la de hash igual al del id cerca del centro.
    /// </summary>
    internal sealed class EnterableRooms
    {
        private sealed class Instance { public uint Hash; public string Name; public Vector3 At; }

        private readonly string _path;
        private readonly MloLayout _layout;
        private List<Instance> _instances;

        public EnterableRooms(string folder)
        {
            _path = Path.Combine(folder, "mlo.txt");
            _layout = new MloLayout(folder);
        }

        public List<Vector3> FloorPoints(InteriorDef def, int max = 8)
        {
            var result = new List<Vector3>();
            if (_instances == null) Load();
            uint idHash = unchecked((uint)Game.GenerateHash(def.Id));
            foreach (var inst in _instances)
            {
                bool byName = Matches(def, inst.Name);
                if (!byName && !(inst.Hash == idHash && inst.At.DistanceTo2D(def.Center) < 60f)) continue;
                var shape = _layout.Get(inst.Hash);
                if (shape == null) continue;
                foreach (var room in shape.Rooms)
                {
                    if (room.Index == 0) continue; // limbo
                    var c = (room.Min + room.Max) * 0.5f;
                    result.Add(inst.At + new Vector3(c.X, c.Y, room.Min.Z + 1f));
                    if (result.Count >= max) return result;
                }
            }
            return result;
        }

        private static bool Matches(InteriorDef def, string name)
        {
            if (string.Equals(def.Id, name, StringComparison.OrdinalIgnoreCase)) return true;
            foreach (string ipl in def.Ipls)
                if (string.Equals(ipl, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private void Load()
        {
            _instances = new List<Instance>();
            try
            {
                if (!File.Exists(_path)) return;
                foreach (string line in File.ReadLines(_path))
                {
                    if (line.Length < 3 || line[0] != 'I' || line[1] != '|') continue;
                    string[] f = line.Split('|');
                    if (f.Length < 4 || !uint.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out uint hash)) continue;
                    string[] p = f[3].Split(';');
                    if (p.Length != 3 || !float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                        || !float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y)
                        || !float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float z)) continue;
                    _instances.Add(new Instance { Hash = hash, Name = f[2], At = new Vector3(x, y, z) });
                }
            }
            catch (Exception) { }
        }
    }
}
