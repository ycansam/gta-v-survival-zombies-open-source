using System;
using System.Collections.Generic;
using UltimoRefugio.Memory;

namespace UltimoRefugio.Convoys
{
    /// <summary>Si la huella de un muelle está libre de cortes, decorado y coches aparcados. Puro: no toca el juego.</summary>
    internal static class DockRules
    {
        private const float CutMargin = 10f, PieceMargin = 1f, CarMargin = 3f, UnknownRadius = 3f;

        /// <returns>Nulo si está libre; si no, qué lo bloquea.</returns>
        public static string Check(Dock dock, IReadOnlyList<Cut> cuts, IReadOnlyList<LayoutPiece> pieces, IReadOnlyList<ParkedSlot> cars)
        {
            foreach (var cut in cuts)
                if (DockGeometry.Gap(dock, cut.x, cut.y) < cut.r + CutMargin) return $"corte {cut.id} ({cut.tipo})";
            foreach (var piece in pieces)
                if (DockGeometry.Gap(dock, piece.x, piece.y) < Radius(piece.modelo) + PieceMargin) return $"decorado {piece.modelo}";
            foreach (var car in cars)
                if (DockGeometry.Gap(dock, car.x, car.y) < CarMargin) return $"coche {car.id}";
            return null;
        }

        /// <summary>Qué elementos del decorado fijo no caben (se omiten, nunca se mueven).</summary>
        public static List<int> Omit(Dock dock, IReadOnlyList<Cut> cuts, IReadOnlyList<LayoutPiece> pieces, IReadOnlyList<ParkedSlot> cars)
        {
            var omitted = new List<int>();
            for (int i = 0; i < DockLayout.Marks.Length; i++)
            {
                var m = DockLayout.Marks[i];
                var p = DockLayout.At(dock, m.Along, m.Side);
                bool blocked = false;
                foreach (var cut in cuts) if (!blocked && Dist(p.X, p.Y, cut.x, cut.y) < cut.r + 2f + m.Radius) blocked = true;
                foreach (var piece in pieces) if (!blocked && Dist(p.X, p.Y, piece.x, piece.y) < Radius(piece.modelo) + m.Radius + 0.5f) blocked = true;
                foreach (var car in cars) if (!blocked && Dist(p.X, p.Y, car.x, car.y) < 2.5f + m.Radius) blocked = true;
                if (blocked) omitted.Add(i);
            }
            return omitted;
        }

        private static float Dist(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        /// <summary>Semidiagonal de la pieza según el catálogo; sin medidas, un valor prudente.</summary>
        public static float Radius(int model)
        {
            var info = ObjectCatalog.Get(model);
            if (info == null || info.largo <= 0f || info.ancho <= 0f) return UnknownRadius;
            return 0.5f * (float)Math.Sqrt(info.largo * info.largo + info.ancho * info.ancho);
        }
    }
}
