using System;
using System.Collections.Generic;
using GTA.Math;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    /// <summary>A* sobre una rejilla alrededor del camión (±82 m): rodea lo ocupado sin alejarse de la carretera.</summary>
    internal sealed class LocalPlanner
    {
        private const int Size = 110, MaxExpansions = 8000, HeapSize = 70000;
        private const float Cell = 1.5f, Wide = 12f, TurnCost = 0.7f, Greed = 1.2f;
        private static readonly int[] Dx = { 1, 1, 0, -1, -1, -1, 0, 1 };
        private static readonly int[] Dy = { 0, 1, 1, 1, 0, -1, -1, -1 };

        private readonly bool[] _blocked = new bool[Size * Size];
        private readonly float[] _lateral = new float[Size * Size];
        private readonly float[] _cost = new float[Size * Size];
        private readonly int[] _before = new int[Size * Size];
        private readonly sbyte[] _dir = new sbyte[Size * Size];
        private readonly float[] _heapF = new float[HeapSize];
        private readonly int[] _heapN = new int[HeapSize];
        private int _heapCount, _ox, _oy;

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
            _heapCount = 0;
            _cost[start] = 0f;
            Push(Octile(start, target) * Greed, start);
            int expanded = 0;
            while (_heapCount > 0 && expanded++ < MaxExpansions)
            {
                Pop(out float priority, out int node);
                // Entrada vieja: ya se llegó a ese nodo por mejor camino.
                if (priority > _cost[node] + Octile(node, target) * Greed + 0.01f) continue;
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
                    Push(through + Octile(next, target) * Greed, next);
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
            if (route == null)
            {
                Array.Clear(_lateral, 0, _lateral.Length);
                return;
            }
            Distances(route);
            // Lejos de la carretera, caro; más allá del ancho de la calzada, cerrado.
            for (int i = 0; i < _lateral.Length; i++)
                if (_lateral[i] > Wide) _blocked[i] = true;
        }

        // Distancia a la ruta de cada celda: se pinta la ruta y se ensancha en dos pasadas.
        private void Distances(Corridor route)
        {
            for (int i = 0; i < _lateral.Length; i++) _lateral[i] = 1e6f;
            var line = route.Line;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                float length = line[i].DistanceTo2D(line[i + 1]);
                for (float d = 0f; d <= length; d += Cell * 0.5f)
                {
                    var p = line[i] + (line[i + 1] - line[i]) * (length < 0.1f ? 0f : d / length);
                    int gx = (int)Math.Floor(p.X / Cell) - _ox, gy = (int)Math.Floor(p.Y / Cell) - _oy;
                    if (gx >= 0 && gy >= 0 && gx < Size && gy < Size) _lateral[gy * Size + gx] = 0f;
                }
            }
            const float Diagonal = Cell * 1.414f;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int i = y * Size + x;
                    float v = _lateral[i];
                    if (x > 0) v = Math.Min(v, _lateral[i - 1] + Cell);
                    if (y > 0)
                    {
                        v = Math.Min(v, _lateral[i - Size] + Cell);
                        if (x > 0) v = Math.Min(v, _lateral[i - Size - 1] + Diagonal);
                        if (x < Size - 1) v = Math.Min(v, _lateral[i - Size + 1] + Diagonal);
                    }
                    _lateral[i] = v;
                }
            for (int y = Size - 1; y >= 0; y--)
                for (int x = Size - 1; x >= 0; x--)
                {
                    int i = y * Size + x;
                    float v = _lateral[i];
                    if (x < Size - 1) v = Math.Min(v, _lateral[i + 1] + Cell);
                    if (y < Size - 1)
                    {
                        v = Math.Min(v, _lateral[i + Size] + Cell);
                        if (x < Size - 1) v = Math.Min(v, _lateral[i + Size + 1] + Diagonal);
                        if (x > 0) v = Math.Min(v, _lateral[i + Size - 1] + Diagonal);
                    }
                    _lateral[i] = v;
                }
        }

        private void Push(float priority, int node)
        {
            if (_heapCount >= HeapSize) return;
            int i = _heapCount++;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (_heapF[parent] <= priority) break;
                _heapF[i] = _heapF[parent];
                _heapN[i] = _heapN[parent];
                i = parent;
            }
            _heapF[i] = priority;
            _heapN[i] = node;
        }

        private void Pop(out float priority, out int node)
        {
            priority = _heapF[0];
            node = _heapN[0];
            float lastF = _heapF[--_heapCount];
            int lastN = _heapN[_heapCount];
            int i = 0;
            while (true)
            {
                int child = i * 2 + 1;
                if (child >= _heapCount) break;
                if (child + 1 < _heapCount && _heapF[child + 1] < _heapF[child]) child++;
                if (_heapF[child] >= lastF) break;
                _heapF[i] = _heapF[child];
                _heapN[i] = _heapN[child];
                i = child;
            }
            _heapF[i] = lastF;
            _heapN[i] = lastN;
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
