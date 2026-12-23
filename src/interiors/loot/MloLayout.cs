using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GTA.Math;

namespace UltimoRefugio.Interiors.Loot
{
    /// <summary>Caja de una habitación en coordenadas locales del interior (filas R de mlo.txt).</summary>
    internal sealed class MloRoomBox
    {
        public int Index;
        public string Name;
        public Vector3 Min, Max;
    }

    /// <summary>Punto de mueble en local, cara superior (filas P de mlo.txt).</summary>
    internal sealed class MloSpot
    {
        public int Room;
        public Vector3 Local;
        public float Half;
        /// <summary>Nombre del modelo del mueble.</summary>
        public string Name;
    }

    /// <summary>Habitaciones y muebles de un interior.</summary>
    internal sealed class MloShape
    {
        public readonly List<MloRoomBox> Rooms = new List<MloRoomBox>();
        public readonly List<MloSpot> Spots = new List<MloSpot>();
    }

    /// <summary>Lee de mlo.txt las filas R y P, una sola vez y bajo demanda. Archivo ausente: sin datos.</summary>
    internal sealed class MloLayout
    {
        private readonly string _path;
        private Dictionary<uint, MloShape> _byHash;

        public MloLayout(string folder) => _path = Path.Combine(folder, "mlo.txt");

        public MloShape Get(uint hash)
        {
            if (_byHash == null) Load();
            return _byHash.TryGetValue(hash, out MloShape shape) ? shape : null;
        }

        private void Load()
        {
            _byHash = new Dictionary<uint, MloShape>();
            try
            {
                if (!File.Exists(_path)) return;
                foreach (string line in File.ReadLines(_path))
                {
                    if (line.Length < 3 || line[1] != '|' || (line[0] != 'R' && line[0] != 'P')) continue;
                    string[] f = line.Split('|');
                    if (f.Length < 5 || !uint.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out uint hash)) continue;
                    if (!int.TryParse(f[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int index)) index = 0;
                    if (!_byHash.TryGetValue(hash, out MloShape shape)) _byHash[hash] = shape = new MloShape();
                    if (line[0] == 'R')
                    {
                        if (f.Length >= 6 && Point(f[4], out Vector3 min) && Point(f[5], out Vector3 max))
                            shape.Rooms.Add(new MloRoomBox { Index = index, Name = f[3], Min = min, Max = max });
                    }
                    else if (f.Length >= 7 && Point(f[5], out Vector3 at))
                    {
                        float.TryParse(f[6], NumberStyles.Float, CultureInfo.InvariantCulture, out float half);
                        shape.Spots.Add(new MloSpot { Room = index, Local = at, Half = half, Name = f[3] });
                    }
                }
            }
            catch (Exception) { }
        }

        private static bool Point(string text, out Vector3 v)
        {
            v = Vector3.Zero;
            string[] p = text.Split(';');
            if (p.Length != 3 || !float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                || !float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y)
                || !float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float z)) return false;
            v = new Vector3(x, y, z);
            return true;
        }
    }
}
