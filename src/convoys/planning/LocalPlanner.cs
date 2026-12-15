using System;
using System.Collections.Generic;
using GTA.Math;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    /// <summary>A* sobre una rejilla alrededor del camión (±112 m): rodea lo ocupado sin alejarse de la carretera.</summary>
    internal sealed class LocalPlanner
    {
        private const int Size = 150, MaxExpansions = 14000;
        private const float Cell = 1.5f, Wide = 12f, TurnCost = 0.7f, Greed = 1.2f;
        private static readonly int[] Dx = { 1, 1, 0, -1, -1, -1, 0, 1 };
        private static readonly int[] Dy = { 0, 1, 1, 1, 0, -1, -1, -1 };

        private readonly bool[] _blocked = new bool[Size * Size];
        private readonly float[] _lateral = new float[Size * Size];
        private readonly float[] _cost = new float[Size * Size];
        private readonly int[] _before = new int[Size * Size];
        private readonly sbyte[] _dir = new sbyte[Size * Size];
        private int _ox, _oy;

        /// <summary>Medio lado de la rejilla en metros.</summary>
        public static float Reach => Size * Cell / 2f;

        /// <param name="route">La carretera hacia el destino; nulo, sin preferencia.</param>
        /// <param name="inflate">Metros de margen alrededor de lo ocupado.</param>
        public List<Vector3> Find(Occupancy occupancy, Vector3 from, Vector3 heading, Vector3 goal, Corridor route, float inflate)
        {
            _ox = (int)Math.Floor(from.X / Cell) - Size / 2;
            _oy = (int)Math.Floor(from.Y / Cell) - Size / 2;
            Fill(occupancy, from, route, inflate);
            int start = Index(from);
            if (start < 0) return null;
            _blocked[start] = false;
            int target = Nearest(goal);
            if (target < 0) return null;

            for (int i = 0; i < _cost.Length; i++)
            {
                _cost[i] = float.MaxValue;
                _before[i] = -1;
                _dir[i] = -1;
            }
            int facing = (int)Math.Round(Math.Atan2(heading.Y, heading.X) / (Math.PI / 4.0));
            var open = new SortedSet<(float F, int N)>();
            _cost[start] = 0f;
            open.Add((Octile(start, target) * Greed, start));
            int expanded = 0;
            while (open.Count > 0 && expanded++ < MaxExpansions)
            {
                var top = open.Min;
                open.Remove(top);
                int node = top.N;
                if (node == target) return Smooth(Walk(target), from);
                int x = node % Size, y = node / Size;
                for (int d = 0; d < 8; d++)
                {
                    // Un camión no gira sobre sí mismo: al salir solo hacia delante.
                    if (node == start && Math.Abs(Turn(d, facing)) > 2) continue;
                    int nx = x + Dx[d], ny = y + Dy[d];
                    if (nx < 0 || ny < 0 || nx >= Size || ny >= Size) continue;
                    int next = ny * Size + nx;
                    if (_blocked[next]) continue;
                    // Entre dos esquinas ocupadas no se pasa en diagonal.
                    if (d % 2 == 1 && (_blocked[y * Size + nx] || _blocked[ny * Size + x])) continue;
                    float step = (d % 2 == 1 ? 1.414f : 1f) * Cell * Away(next);
                    if (_dir[node] >= 0) step += TurnCost * Math.Abs(Turn(d, _dir[node]));
                    float through = _cost[node] + step;
                    if (through >= _cost[next]) continue;
                    _cost[next] = through;
                    _before[next] = node;
                    _dir[next] = (sbyte)d;
                    open.Add((through + Octile(next, target) * Greed, next));
                }
            }
            return null;
        }

        private void Fill(Occupancy occupancy, Vector3 center, Corridor route, float inflate)
        {
            Array.Clear(_blocked, 0, _blocked.Length);
            int r = (int)Math.Ceiling(inflate / Cell);
            foreach (var (cx, cy) in occupancy.Inside(center, Reach + inflate))
            {
                int gx0 = (int)Math.Floor((cx + 0.5f) / Cell) - _ox, gy0 = (int)Math.Floor((cy + 0.5f) / Cell) - _oy;
                for (int x = -r; x <= r; x++)
                    for (int y = -r; y <= r; y++)
                    {
                        if ((x * x + y * y) * Cell * Cell > inflate * inflate + Cell * Cell) continue;
                        int gx = gx0 + x, gy = gy0 + y;
                        if (gx >= 0 && gy >= 0 && gx < Size && gy < Size) _blocked[gy * Size + gx] = true;
                    }
            }
            for (int i = 0; i < _lateral.Length; i++) _lateral[i] = 0f;
            if (route == null) return;
            // Lejos de la carretera, caro; más allá del ancho de la calzada, cerrado.
            for (int gy = 0; gy < Size; gy++)
                for (int gx = 0; gx < Size; gx++)
                {
                    route.Along(new Vector3((_ox + gx + 0.5f) * Cell, (_oy + gy + 0.5f) * Cell, center.Z), out float lateral);
                    _lateral[gy * Size + gx] = lateral;
                    if (lateral > Wide) _blocked[gy * Size + gx] = true;
                }
        }

        private float Away(int index) => _lateral[index] < 6f ? 1f : _lateral[index] < 9f ? 2.5f : 6f;

        private int Index(Vector3 p)
        {
            int x = (int)Math.Floor(p.X / Cell) - _ox, y = (int)Math.Floor(p.Y / Cell) - _oy;
            return x < 0 || y < 0 || x >= Size || y >= Size ? -1 : y * Size + x;
        }

        // La celda libre más cercana al destino, dentro de la rejilla.
        private int Nearest(Vector3 goal)
        {
            int gx = Math.Max(1, Math.Min(Size - 2, (int)Math.Floor(goal.X / Cell) - _ox));
            int gy = Math.Max(1, Math.Min(Size - 2, (int)Math.Floor(goal.Y / Cell) - _oy));
            for (int r = 0; r <= 10; r++)
                for (int x = -r; x <= r; x++)
                    for (int y = -r; y <= r; y++)
                    {
                        if (Math.Max(Math.Abs(x), Math.Abs(y)) != r) continue;
                        int nx = gx + x, ny = gy + y;
                        if (nx >= 0 && ny >= 0 && nx < Size && ny < Size && !_blocked[ny * Size + nx]) return ny * Size + nx;
                    }
            return -1;
        }

        private static int Turn(int a, int b)
        {
            int d = Math.Abs(a - b) % 8;
            return Math.Min(d, 8 - d);
        }

        private static float Octile(int a, int b)
        {
            float dx = Math.Abs(a % Size - b % Size), dy = Math.Abs(a / Size - b / Size);
            return Cell * (Math.Max(dx, dy) + 0.414f * Math.Min(dx, dy));
        }

        private List<int> Walk(int end)
        {
            var cells = new List<int>();
            for (int at = end; at >= 0; at = _before[at]) cells.Add(at);
            cells.Reverse();
            return cells;
        }

        private Vector3 World(int cell, float z) => new Vector3((_ox + cell % Size + 0.5f) * Cell, (_oy + cell / Size + 0.5f) * Cell, z);

        // Se estiran los tramos rectos y después se redondean las esquinas.
        private List<Vector3> Smooth(List<int> cells, Vector3 from)
        {
            var points = new List<Vector3> { from };
            int anchor = 0;
            while (anchor < cells.Count - 1)
            {
                int far = cells.Count - 1;
                while (far > anchor + 1 && !Visible(cells[anchor], cells[far])) far--;
                points.Add(World(cells[far], from.Z));
                anchor = far;
            }
            for (int pass = 0; pass < 3 && points.Count > 2; pass++)
            {
                var cut = new List<Vector3> { points[0] };
                for (int i = 0; i + 1 < points.Count; i++)
                {
                    cut.Add(points[i] * 0.75f + points[i + 1] * 0.25f);
                    cut.Add(points[i] * 0.25f + points[i + 1] * 0.75f);
                }
                cut.Add(points[points.Count - 1]);
                points = cut;
            }
            return points;
        }

        private bool Visible(int a, int b)
        {
            int x0 = a % Size, y0 = a / Size, x1 = b % Size, y1 = b / Size;
            int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
            for (int i = 1; i < steps; i++)
            {
                int x = x0 + (x1 - x0) * i / steps, y = y0 + (y1 - y0) * i / steps;
                if (_blocked[y * Size + x]) return false;
            }
            return true;
        }
    }
}
