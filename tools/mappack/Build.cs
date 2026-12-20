using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using CodeWalker.GameFiles;
using SharpDX;

namespace MapPack
{
    /// <summary>Genera todos los .ymap por grupo (carpeta de salida\ymap\&lt;grupo&gt;), vehiculos.json y rendimiento.txt.</summary>
    internal sealed class Build
    {
        private const float MaxLodThirdParty = 300f, CappedLod = 250f;
        private readonly Names _names = new Names();
        private readonly List<string> _vehicles = new List<string>();
        private readonly StringBuilder _report = new StringBuilder();
        private readonly Dictionary<string, List<CellInfo>> _cells = new Dictionary<string, List<CellInfo>>();
        private readonly string _maps, _out;

        public Build(string maps, string output) { _maps = maps; _out = output; }

        public int Run(string vehiclesJson)
        {
            _names.Load(Path.Combine(_maps, "au", "n", "Expanded ObjectList.ini"));
            _names.Load(Path.Combine(_maps, "au", "n", "ObjectList.ini"));
            string ymaps = Path.Combine(_out, "ymap");
            if (Directory.Exists(ymaps)) Directory.Delete(ymaps, true);

            Convert("rodeo", "rodeo", Path.Combine(_maps, "au", "x", "rodeo.xml"));
            Convert("ab", "abandoned", Path.Combine(_maps, "abandoned", "x", "ab.xml"));
            Retarget("vine", Path.Combine(_maps, "vine", "y", "Vine_World_1.22.ymap"));
            Retarget("grove", Path.Combine(_maps, "grove", "y", "GSTOvergrown.ymap"));
            AsIs("freeway", Path.Combine(_maps, "freeway", "y"));
            AsIs("mrpd", Path.Combine(_maps, "mrpd", "y"));

            WriteJson(vehiclesJson);
            WriteReport();
            return 0;
        }

        private void Emit(string group, List<CellInfo> cells)
        {
            string dir = Path.Combine(_out, "ymap", group);
            Directory.CreateDirectory(dir);
            foreach (var c in cells) File.WriteAllBytes(Path.Combine(dir, c.Name + ".ymap"), c.Data);
            _cells[group] = cells;
        }

        private void Convert(string group, string source, string xml)
        {
            var ents = new List<CEntityDef>();
            foreach (var o in MapEditorXml.Read(xml))
            {
                if (o.Type == "Prop")
                    ents.Add(YmapWriter.Entity(o.Hash, new Vector3(o.X, o.Y, o.Z), new Quaternion(o.Qx, o.Qy, o.Qz, o.Qw), _names.LodDist(o.Hash)));
                else
                    _vehicles.Add(VehicleJson(source, o));
            }
            Emit(group, YmapWriter.Cells($"apoc_{group}", ents));
        }

        private void Retarget(string group, string ymapFile)
        {
            var y = YmapWriter.Read(File.ReadAllBytes(ymapFile));
            var ents = new List<CEntityDef>();
            foreach (var e in y.AllEntities)
            {
                var c = e._CEntityDef;
                if (c.parentIndex != -1 || c.numChildren != 0) throw new Exception($"{group}: jerarquía LOD, no se trocea");
                if (c.lodDist > MaxLodThirdParty) { c.lodDist = CappedLod; if (c.childLodDist > CappedLod) c.childLodDist = CappedLod; }
                ents.Add(c);
            }
            Emit(group, YmapWriter.Cells($"apoc_{group}", ents));
        }

        private void AsIs(string group, string dir)
        {
            string dst = Path.Combine(_out, "ymap", group);
            Directory.CreateDirectory(dst);
            var cells = new List<CellInfo>();
            foreach (var f in Directory.GetFiles(dir))
            {
                File.Copy(f, Path.Combine(dst, Path.GetFileName(f)));
                if (!f.EndsWith(".ymap")) continue;
                var y = YmapWriter.Read(File.ReadAllBytes(f));
                cells.Add(new CellInfo { Name = Path.GetFileNameWithoutExtension(f), Entities = y.AllEntities.Length, MaxLod = y.AllEntities.Max(e => e._CEntityDef.lodDist),
                    Cx = (int)((y.CMapData.entitiesExtentsMin.X + y.CMapData.entitiesExtentsMax.X) / 2), Cy = (int)((y.CMapData.entitiesExtentsMin.Y + y.CMapData.entitiesExtentsMax.Y) / 2) });
            }
            _cells[group] = cells;
        }

        private string VehicleJson(string source, MapObject o)
        {
            var n = _names.Name(o.Hash);
            Func<float, string> f = v => v.ToString("0.####", CultureInfo.InvariantCulture);
            return $"  {{\"fuente\":\"{source}\",\"tipo\":\"{o.Type}\",\"modelo\":{(n == null ? "null" : "\"" + n + "\"")},\"hash\":{o.Hash}," +
                   $"\"pos\":[{f(o.X)},{f(o.Y)},{f(o.Z)}],\"rot\":[{f(o.Rx)},{f(o.Ry)},{f(o.Rz)}],\"dinamico\":{(o.Dynamic ? "true" : "false")}}}";
        }

        private void WriteJson(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string json = "[\n" + string.Join(",\n", _vehicles) + "\n]\n";
            File.WriteAllText(path, json, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(_out, "vehiculos.json"), json, new UTF8Encoding(false));
        }

        private void WriteReport()
        {
            int total = 0, worst = 0;
            _report.AppendLine("Rendimiento del paquete apocalipsis (celdas de 200 m; 'vecindad' = entidades de las celdas con centro a menos de 300 m en X e Y, peor caso de carga a la vez)");
            _report.AppendLine($"ymap totales: {_cells.Values.Sum(c => c.Count)}");
            foreach (var g in _cells.OrderBy(k => k.Key))
            {
                int sum = g.Value.Sum(c => c.Entities);
                total += sum;
                _report.AppendLine($"\n[{g.Key}] ymap={g.Value.Count} entidades={sum} mayor lodDist={g.Value.Max(c => c.MaxLod):0} max por celda={g.Value.Max(c => c.Entities)}");
                foreach (var c in g.Value)
                {
                    int near = g.Value.Where(o => Math.Abs(o.Cx - c.Cx) <= 300 && Math.Abs(o.Cy - c.Cy) <= 300).Sum(o => o.Entities);
                    worst = Math.Max(worst, near);
                    _report.AppendLine($"  {c.Name,-20} centro=({c.Cx},{c.Cy}) entidades={c.Entities,5} lodDist max={c.MaxLod,4:0} vecindad={near}");
                }
            }
            _report.AppendLine($"\nTOTAL entidades={total} peor vecindad (un grupo)={worst}");
            File.WriteAllText(Path.Combine(_out, "rendimiento.txt"), _report.ToString(), new UTF8Encoding(false));
            Console.WriteLine(_report.ToString());
        }
    }
}
