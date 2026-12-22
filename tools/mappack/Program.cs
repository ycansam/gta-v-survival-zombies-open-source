using System;
using System.IO;
using System.Linq;
using CodeWalker.GameFiles;
using SharpDX;

namespace MapPack
{
    internal static class Program
    {
        private const string Usage = @"MapPack:
  build <mapas> <salida> <vehiculos.json>        genera salida\ymap\<grupo>\*.ymap, vehiculos.json y rendimiento.txt
  xml2ymap <xml> <salida.ymap>                   convierte los Prop de un XML de Map Editor en un ymap (sin celdas)
  pack <carpeta GTA V> <carpeta con grupos> <dlc.rpf> <nombre>
  verify <carpeta GTA V> <carpeta ymap> [rpf a cotejar...]
  shaders <carpeta GTA V> <modelos.txt> <salida.txt>   shaders por modelo; SOSPECHOSO si usa .fxc con Buffer/UAVBuffer
  around <carpeta GTA V> <x> <y> <radio> <salida.csv>   conteo de modelos por tipo en un círculo
  celdas <carpeta GTA V> <tamaño celda> <salida.csv>   conteo por tipo y celda de todo el mapa
  interiores <carpeta GTA V> <carpeta salida>   registro de MLO: mlo.txt y mlo-cobertura.txt
  luces <carpeta GTA V> <salida luces.txt>   posiciones de farolas, semáforos y luces de pared exteriores (modelo|x|y|z)
  list <carpeta GTA V> <rpf> [volcar xml]   |   info <carpeta ymap> [muestra]";

        private static int Main(string[] a)
        {
            try
            {
                switch (a.Length > 0 ? a[0] : "")
                {
                    case "build" when a.Length == 4: return new Build(a[1], a[2]).Run(a[3]);
                    case "xml2ymap" when a.Length == 3: return Xml2Ymap(a[1], a[2]);
                    case "pack" when a.Length == 5: Packer.Pack(a[1], a[2], a[3], a[4]); return 0;
                    case "verify" when a.Length >= 3: return Verify.Run(a[1], a[2], a.Length > 3 ? a.Skip(3).ToArray() : new string[0]);
                    case "shaders" when a.Length == 4: return Shaders.Run(a[1], a[2], a[3]);
                    case "around" when a.Length == 6: return Sweep.Around(a[1], float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[4], System.Globalization.CultureInfo.InvariantCulture), a[5]);
                    case "celdas" when a.Length == 4: return Sweep.Celdas(a[1], float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture), a[3]);
                    case "interiores" when a.Length == 3: return Interiors.Run(a[1], a[2]);
                    case "luces" when a.Length == 3: return Lights.Run(a[1], a[2]);
                    case "list" when a.Length >= 3: return Inspect.Run(a[1], a[2], a.Length > 3);
                    case "info" when a.Length >= 2: return YmapInfo.Run(a[1], a.Length > 2 ? int.Parse(a[2]) : 0);
                }
            }
            catch (Exception e) { Console.Error.WriteLine(e); return 2; }
            Console.Error.WriteLine(Usage);
            return 1;
        }

        private static int Xml2Ymap(string xml, string output)
        {
            var ents = new System.Collections.Generic.List<CEntityDef>();
            foreach (var o in MapEditorXml.Read(xml))
                if (o.Type == "Prop") ents.Add(YmapWriter.Entity(o.Hash, new Vector3(o.X, o.Y, o.Z), new Quaternion(o.Qx, o.Qy, o.Qz, o.Qw), 150f));
            File.WriteAllBytes(output, YmapWriter.Build(Path.GetFileNameWithoutExtension(output), ents));
            Console.WriteLine($"{ents.Count} entidades en {output}");
            return 0;
        }
    }
}
