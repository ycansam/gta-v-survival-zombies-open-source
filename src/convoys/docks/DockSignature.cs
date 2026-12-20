using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Convoys
{
    /// <summary>Resumen estable de lo que rodea a un muelle: si cambia, hay que revalidarlo.</summary>
    internal static class DockSignature
    {
        private const float Near = 12f, CutExtra = 22f;

        public static string Of(Dock dock, IReadOnlyList<Cut> cuts, IReadOnlyList<LayoutPiece> pieces, IReadOnlyList<ParkedSlot> cars)
        {
            var parts = new List<string>();
            foreach (var cut in cuts)
                if (DockGeometry.Gap(dock, cut.x, cut.y) < cut.r + CutExtra) parts.Add($"c|{cut.tipo}|{cut.x:0}|{cut.y:0}|{cut.r:0}|{cut.paso}");
            foreach (var piece in pieces)
            {
                if (DockGeometry.Gap(dock, piece.x, piece.y) >= Near + DockRules.Radius(piece.modelo)) continue;
                var info = ObjectCatalog.Get(piece.modelo);
                parts.Add($"p|{piece.modelo}|{Math.Round(piece.x * 2) / 2:0.0}|{Math.Round(piece.y * 2) / 2:0.0}|{info?.movil}|{info?.largo:0.0}|{info?.ancho:0.0}");
            }
            foreach (var car in cars)
                if (DockGeometry.Gap(dock, car.x, car.y) < Near) parts.Add($"k|{car.x:0}|{car.y:0}|{car.estado}");
            parts.Add($"l|{DockLayout.Version}");
            parts.Sort(StringComparer.Ordinal);
            parts.Add($"d|{dock.rumbo:0}|{dock.x:0}|{dock.y:0}");
            return Hash(string.Join("\n", parts));
        }

        // FNV-1a de 64 bits: estable entre ejecuciones, a diferencia de string.GetHashCode.
        private static string Hash(string text)
        {
            ulong hash = 14695981039346656037UL;
            foreach (char c in text) hash = (hash ^ c) * 1099511628211UL;
            return hash.ToString("x16");
        }
    }
}
