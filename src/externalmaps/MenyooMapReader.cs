using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using GTA.Math;

namespace UltimoRefugio.ExternalMaps
{
    /// <summary>Lee un mapa XML de Menyoo (Object Spooner) y devuelve sus objetos. Ignora personajes, vehículos y piezas enganchadas a otras.</summary>
    internal static class MenyooMapReader
    {
        private const int PropType = 3, VehicleType = 2;

        public static List<MapPlacement> Read(string path)
        {
            var result = new List<MapPlacement>();
            var doc = XDocument.Load(path);
            string file = System.IO.Path.GetFileName(path);
            int index = -1;
            foreach (var node in doc.Descendants("Placement"))
            {
                index++;
                int type = Int(node.Element("Type"));
                if (type != PropType && type != VehicleType) continue;
                if ((string)node.Element("Attachment")?.Attribute("isAttached") == "true") continue;
                var place = node.Element("PositionRotation");
                string hash = (string)node.Element("ModelHash");
                if (place == null || string.IsNullOrEmpty(hash)) continue;
                uint model;
                string digits = hash.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? hash.Substring(2) : hash;
                if (!uint.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out model)) continue;
                result.Add(new MapPlacement
                {
                    Hash = model,
                    Position = new Vector3(Num(place, "X"), Num(place, "Y"), Num(place, "Z")),
                    Rotation = new Vector3(Num(place, "Pitch"), Num(place, "Roll"), Num(place, "Yaw")),
                    Frozen = (string)node.Element("FrozenPos") != "false",
                    Name = (string)node.Element("HashName") ?? "",
                    Key = file + "#" + index,
                    Vehicle = type == VehicleType,
                });
            }
            return result;
        }

        public static IEnumerable<string> Files(string folder) =>
            System.IO.Directory.Exists(folder) ? System.IO.Directory.GetFiles(folder, "*.xml").OrderBy(f => f) : Enumerable.Empty<string>();

        private static int Int(XElement e) => e != null && int.TryParse(e.Value, out int v) ? v : 0;

        private static float Num(XElement parent, string name) =>
            float.TryParse((string)parent.Element(name), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;
    }
}
