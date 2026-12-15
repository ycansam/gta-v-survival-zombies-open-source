using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Lo que los camiones saben que está ocupado, en celdas de 1 m del mundo: lo que ven sus rayos (caduca
    /// pronto, o más tarde si es mapa) y las piezas conocidas del decorado. Lo comparten todos.
    /// </summary>
    internal sealed class Occupancy
    {
        public const int MapMs = 15000, SeenMs = 8000, PieceMs = 3000;
        private const float PieceRadius = 2.5f, PieceReach = 100f;
        private const int PurgeMs = 2000, RefreshMs = 1000;

        private readonly Dictionary<long, int> _cells = new Dictionary<long, int>();
        private readonly Func<IEnumerable<Vector3>> _pieces;
        private int _purgeAt, _refreshAt;

        public Occupancy(Func<IEnumerable<Vector3>> pieces) => _pieces = pieces;

        private static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;

        public static int Cell(float meters) => (int)Math.Floor(meters);

        public void Mark(Vector3 at, int ms)
        {
            long key = Key(Cell(at.X), Cell(at.Y));
            int until = Game.GameTime + ms;
            if (!_cells.TryGetValue(key, out int old) || old < until) _cells[key] = until;
        }

        public void MarkDisk(Vector3 center, float radius, int ms)
        {
            int r = (int)Math.Ceiling(radius), cx = Cell(center.X), cy = Cell(center.Y);
            int until = Game.GameTime + ms;
            for (int x = -r; x <= r; x++)
                for (int y = -r; y <= r; y++)
                    if (x * x + y * y <= radius * radius)
                    {
                        long key = Key(cx + x, cy + y);
                        if (!_cells.TryGetValue(key, out int old) || old < until) _cells[key] = until;
                    }
        }

        public bool Occupied(int x, int y) => _cells.TryGetValue(Key(x, y), out int until) && until > Game.GameTime;

        /// <summary>Hay algo ocupado a menos de r metros de ese punto.</summary>
        public bool Near(Vector3 at, float radius)
        {
            int r = (int)Math.Ceiling(radius), cx = Cell(at.X), cy = Cell(at.Y);
            for (int x = -r; x <= r; x++)
                for (int y = -r; y <= r; y++)
                    if (x * x + y * y <= radius * radius && Occupied(cx + x, cy + y)) return true;
            return false;
        }

        /// <summary>Las celdas ocupadas dentro de un recuadro, para dibujarlas o para el planificador.</summary>
        public IEnumerable<(int X, int Y)> Inside(Vector3 center, float half)
        {
            int now = Game.GameTime;
            float x0 = center.X - half, x1 = center.X + half, y0 = center.Y - half, y1 = center.Y + half;
            foreach (var pair in _cells)
            {
                if (pair.Value <= now) continue;
                int x = (int)(pair.Key >> 32), y = (int)(uint)pair.Key;
                if (x >= x0 && x <= x1 && y >= y0 && y <= y1) yield return (x, y);
            }
        }

        /// <summary>Vuelve a anotar las piezas del decorado que quedan cerca de algún camión y limpia lo caducado.</summary>
        public void Refresh(IReadOnlyList<Vector3> trucks)
        {
            int now = Game.GameTime;
            if (now >= _purgeAt)
            {
                _purgeAt = now + PurgeMs;
                foreach (long key in _cells.Where(c => c.Value <= now).Select(c => c.Key).ToList()) _cells.Remove(key);
            }
            if (now < _refreshAt || trucks.Count == 0) return;
            _refreshAt = now + RefreshMs;
            foreach (var piece in _pieces())
                if (trucks.Any(t => t.DistanceTo2D(piece) < PieceReach)) MarkDisk(piece, PieceRadius, PieceMs);
        }
    }
}
