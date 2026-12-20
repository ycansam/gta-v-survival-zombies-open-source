using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;

namespace MapPack
{
    internal sealed class MapObject
    {
        public string Type;
        public uint Hash;
        public float X, Y, Z;          // posición
        public float Rx, Ry, Rz;       // Euler (grados), solo informativo
        public float Qx, Qy, Qz, Qw;   // cuaternión del juego (GET_ENTITY_QUATERNION)
        public bool Dynamic;
    }

    /// <summary>Lee el XML de Map Editor: cada MapObject trae Hash del modelo y su cuaternión.</summary>
    internal static class MapEditorXml
    {
        public static List<MapObject> Read(string path)
        {
            var list = new List<MapObject>();
            foreach (var m in XDocument.Load(path).Descendants("MapObject"))
            {
                var p = m.Element("Position"); var r = m.Element("Rotation"); var q = m.Element("Quaternion");
                if (p == null || q == null) continue;
                list.Add(new MapObject
                {
                    Type = (string)m.Element("Type"),
                    Hash = unchecked((uint)long.Parse((string)m.Element("Hash"), CultureInfo.InvariantCulture)),
                    X = F(p.Element("X")), Y = F(p.Element("Y")), Z = F(p.Element("Z")),
                    Rx = r == null ? 0 : F(r.Element("X")), Ry = r == null ? 0 : F(r.Element("Y")), Rz = r == null ? 0 : F(r.Element("Z")),
                    Qx = F(q.Element("X")), Qy = F(q.Element("Y")), Qz = F(q.Element("Z")), Qw = F(q.Element("W")),
                    Dynamic = string.Equals((string)m.Element("Dynamic"), "true", StringComparison.OrdinalIgnoreCase),
                });
            }
            return list;
        }

        private static float F(XElement e) => e == null ? 0 : float.Parse(e.Value, CultureInfo.InvariantCulture);
    }
}
