using System.IO;
using System.Linq;

namespace NightPatch
{
    /// <summary>Apunta en la lista del juego los paquetes puestos en mods\update\x64\dlcpacks.</summary>
    internal static class DlcList
    {
        public static string Register(string xml, string game)
        {
            string packs = Path.Combine(game, "mods", "update", "x64", "dlcpacks");
            if (!Directory.Exists(packs)) return xml;
            foreach (var name in Directory.GetDirectories(packs).Where(d => File.Exists(Path.Combine(d, "dlc.rpf")))
                         .Select(Path.GetFileName))
            {
                string item = $"dlcpacks:/{name}/";
                int end = xml.LastIndexOf("</Paths>", System.StringComparison.Ordinal);
                if (end >= 0 && xml.IndexOf(item, System.StringComparison.OrdinalIgnoreCase) < 0)
                    xml = xml.Insert(end, $"  <Item>{item}</Item>\r\n\t");
            }
            return xml;
        }
    }
}
