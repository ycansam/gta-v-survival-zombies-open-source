using System.Collections.Generic;
using System.Linq;
using GTA.Math;
using UltimoRefugio.Config;

namespace UltimoRefugio.Convoys
{
    /// <summary>Un sitio con muelle: un asentamiento (o una parada de ruta sin asentamiento) y los extremos de ruta que terminan en él.</summary>
    internal sealed class DockSite
    {
        public string Id, Tipo;
        public Vector3 At;
        /// <summary>Radio del recinto: el muelle queda fuera de su corte.</summary>
        public float Inner;
        public bool Parada;
        public readonly List<(int Route, int Side, Vector3 End, Vector3 Previous)> Ends = new List<(int, int, Vector3, Vector3)>();
    }

    /// <summary>
    /// Reparte los muelles: un solo sitio por refugio, campamento, base o fortaleza (los cortes a menos de 100 m son el mismo sitio),
    /// y cada extremo de ruta cuelga del sitio que tiene a menos de 120 m. Un extremo sin asentamiento es una parada propia.
    /// </summary>
    internal static class DockSites
    {
        public static readonly HashSet<string> Docked = new HashSet<string> { "base", "campamento", "fortaleza", "refugiados", "refugio" };
        private const float Merge = 100f, Attach = 120f, ShareStop = 30f;
        private static readonly string[] Priority = { "fortaleza", "base", "campamento", "refugio", "refugiados" };

        public static List<DockSite> Build(IReadOnlyList<Cut> cuts)
        {
            var sites = new List<DockSite>();
            foreach (var cut in cuts.Where(c => !c.paso && Docked.Contains(c.tipo)).OrderBy(c => System.Array.IndexOf(Priority, c.tipo)))
            {
                var near = sites.FirstOrDefault(s => !s.Parada && s.At.DistanceTo2D(cut.At) < Merge);
                if (near != null) { near.Inner = System.Math.Max(near.Inner, cut.r); continue; }
                sites.Add(new DockSite { Id = cut.id, Tipo = cut.tipo, At = cut.At, Inner = cut.r });
            }
            for (int route = 0; route < ConvoySettings.Routes.Length; route++)
            {
                var path = ConvoySettings.Routes[route];
                for (int side = 0; side < 2; side++)
                {
                    var end = side == 0 ? path[0] : path[path.Length - 1];
                    var previous = side == 0 ? path[1] : path[path.Length - 2];
                    var site = sites.Where(s => !s.Parada && s.At.DistanceTo2D(end) < Attach).OrderBy(s => s.At.DistanceTo2D(end)).FirstOrDefault()
                        ?? sites.FirstOrDefault(s => s.Parada && s.At.DistanceTo2D(end) < ShareStop);
                    if (site == null)
                    {
                        float inner = cuts.Where(c => !c.paso && c.At.DistanceTo2D(end) < 20f).Select(c => c.r).DefaultIfEmpty(0f).Max();
                        sites.Add(site = new DockSite { Id = $"parada{route}e{side}", Tipo = "parada", At = end, Inner = inner, Parada = true });
                    }
                    site.Ends.Add((route, side, end, previous));
                }
            }
            return sites;
        }
    }
}
