using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UltimoRefugio.Enterables;

namespace LootSim
{
    /// <summary>Cada puerta lleva a un interior que existe en mlo.txt y es de su tipo.</summary>
    internal static class Sites
    {
        private sealed class Row { public string Ymap, Name, Type; public float X, Y; }
        private sealed class Site { public string Id, Kind; public string[] Ipls = new string[0]; public float X, Y; public bool Fixed, Direct; }

        public static void Run(List<string> failures)
        {
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder != null && !File.Exists(Path.Combine(folder.FullName, "data", "interiores", "mlo.txt"))) folder = folder.Parent;
            if (folder == null) { failures.Add("sitios: no se encuentra data/interiores/mlo.txt"); return; }
            string data = Path.Combine(folder.FullName, "data", "interiores");
            var rows = Rows(Path.Combine(data, "mlo.txt"));
            var direct = new HashSet<string>(File.ReadAllLines(Path.Combine(data, "directos.txt")).Select(l => l.Trim()));
            var sites = Table(Path.Combine(folder.FullName, "src", "enterables", "EnterableTable.cs"))
                .Concat(Catalog(Path.Combine(data, "interiores.csv"))).ToList();
            foreach (var site in sites) site.Direct |= direct.Contains(site.Id);
            if (sites.Count(s => s.Fixed) < 20) failures.Add("sitios: no se lee la tabla fija");

            foreach (var site in sites) Check(site, rows, failures);
            for (int i = 0; i < sites.Count; i++)
                for (int j = i + 1; j < sites.Count; j++)
                    if (Far(sites[i].X, sites[i].Y, sites[j].X, sites[j].Y) < 2f)
                        failures.Add($"sitios: {sites[i].Id} y {sites[j].Id} comparten puerta");
        }

        private static void Check(Site site, List<Row> rows, List<string> failures)
        {
            var point = SiteInteriors.For(site.Id);
            if (point != null)
            {
                var near = rows.Where(r => r.Ymap.Equals(point.Ymap, StringComparison.OrdinalIgnoreCase)).ToList();
                if (near.Count == 0) { failures.Add($"sitios: {site.Id}: {point.Ymap} no está en mlo.txt"); return; }
                if (near.All(r => Far(r.X, r.Y, point.X, point.Y) > 60f)) failures.Add($"sitios: {site.Id}: el punto está lejos de {point.Ymap}");
                if (!near.Any(r => Fits(site.Kind, r))) failures.Add($"sitios: {site.Id} ({site.Kind}) lleva a {near[0].Name} ({near[0].Type})");
            }
            if (site.Direct)
            {
                float reach = site.Id == "hosp_pillbox" ? 16f : 12f;
                if (!rows.Any(r => Fits(site.Kind, r) && Far(r.X, r.Y, site.X, site.Y) <= reach))
                    failures.Add($"sitios: {site.Id} es directo y no tiene un interior de su tipo al lado");
                return;
            }
            if (point != null) return;
            var own = rows.Where(r => site.Ipls.Any(i => i.Equals(r.Ymap, StringComparison.OrdinalIgnoreCase))).ToList();
            if (own.Count == 0) failures.Add($"sitios: {site.Id} sin interior");
            else if (!own.Any(r => Fits(site.Kind, r))) failures.Add($"sitios: {site.Id} ({site.Kind}) lleva a {own[0].Name} ({own[0].Type})");
        }

        // Clase de sitio (LootPlace de la tabla o tipo del csv) contra el MLO.
        private static bool Fits(string kind, Row row)
        {
            string name = row.Name, type = row.Type;
            switch (kind)
            {
                case "Police": case "comisaria": return type == "comisaria";
                case "Hospital": case "hospital": return type == "hospital";
                case "Garage": case "Workshop": case "garaje": case "taller": return type == "garaje" || type == "taller";
                case "Office": case "oficina": return type == "oficina" || name == "m24_1_dlc_int_bounty";
                case "Supermarket": case "Shop": case "tienda": return type == "supermercado" || type == "tienda";
                case "Armory": return type == "armeria" || name == "v_gun2";
                case "almacen": return type == "almacen" || name == "xm3_dlc_int_03_xm3";
                case "Home": case "vivienda": return type == "vivienda" || name == "v_studio_lo";
                case "banco": return name == "v_finalebank";
                case "club": case "casino": return true;
                default: return false;
            }
        }

        private static IEnumerable<Site> Table(string path) =>
            Regex.Matches(File.ReadAllText(path), @"Add\(""(\w+)"",\s*""[^""]*"",\s*(\w+),\s*(-?[\d.]+)f,\s*(-?[\d.]+)f")
                .Cast<Match>().Select(m => new Site
                {
                    Id = m.Groups[1].Value, Kind = m.Groups[2].Value, X = Number(m.Groups[3].Value), Y = Number(m.Groups[4].Value), Fixed = true,
                });

        private static IEnumerable<Site> Catalog(string path) =>
            File.ReadAllLines(path).Where(l => !l.StartsWith("#")).Select(l => l.Split('|'))
                .Where(c => c.Length >= 10 && c[8] == "1" && c[5].Split(';').Length == 3)
                .Select(c => new Site
                {
                    Id = c[0], Kind = c[2], Ipls = c[3].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries),
                    X = Number(c[5].Split(';')[0]), Y = Number(c[5].Split(';')[1]), Direct = c.Length > 10 && c[10] == "1",
                });

        private static List<Row> Rows(string path)
        {
            var lines = File.ReadAllLines(path).Select(l => l.Split('|')).ToList();
            var types = lines.Where(f => f[0] == "T").GroupBy(f => f[1]).ToDictionary(g => g.Key, g => g.First());
            return lines.Where(f => f[0] == "I" && types.ContainsKey(f[1])).Select(f => new Row
            {
                Ymap = f[2], Name = types[f[1]][2], Type = types[f[1]][3],
                X = Number(f[3].Split(';')[0]), Y = Number(f[3].Split(';')[1]),
            }).ToList();
        }

        private static float Far(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        private static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
    }
}
