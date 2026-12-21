using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>
    /// En depuración, pinta el mapa de rojo a verde según cuántos infectados admite cada zona. Se calcula poco a poco
    /// en una rejilla de 100 m, se suaviza (esquinas redondeadas, sin manchas sueltas) y se funde en rectángulos.
    /// </summary>
    internal sealed class DebugDensity
    {
        private const float MinX = -3800f, MaxX = 4600f, MinY = -4000f, MaxY = 8000f, BaseCell = 100f;
        private const int Alpha = 100, PerFrame = 90, MaxBlips = 650, SmoothPasses = 2;
        private const string Sea = "OCEANA";

        private readonly List<Blip> _blips = new List<Blip>();
        private Density?[,] _grid;
        private int _cursor, _signature;

        /// <summary>Cambia si cambia algún cupo real: el mapa se vuelve a pintar.</summary>
        private static int Signature()
        {
            int hash = 17;
            foreach (Density d in System.Enum.GetValues(typeof(Density))) hash = hash * 31 + DensitySettings.Effective(d);
            return hash;
        }

        public void Update(bool on)
        {
            if (!on)
            {
                Clear();
                _grid = null;
                _cursor = 0;
                return;
            }
            if (_signature != Signature())
            {
                _signature = Signature();
                Clear();
                _grid = null;
                _cursor = 0;
            }
            if (_blips.Count > 0) return;
            int columns = (int)((MaxX - MinX) / BaseCell), rows = (int)((MaxY - MinY) / BaseCell);
            if (_grid == null) _grid = new Density?[columns, rows];
            for (int n = 0; n < PerFrame && _cursor < columns * rows; n++, _cursor++)
                _grid[_cursor % columns, _cursor / columns] = Land(_cursor % columns, _cursor / columns);
            if (_cursor >= columns * rows) Paint();
        }

        /// <summary>Qué nivel tiene el sitio donde está el jugador, y la leyenda.</summary>
        public void Draw(Vector3 player)
        {
            var density = Zones.At(player);
            Text($"Zona {Zones.Name(player)}: {Label(density)} (cupo {Zones.Quota(player)})", 130f);
            Text(Legend, 148f);
        }

        public const string Legend = "Infectados en el mapa: ~g~pocos  ~y~medio  ~o~peligroso  ~r~muy alto  ~b~nadie";

        public void Clear()
        {
            foreach (var blip in _blips) if (blip.Exists()) blip.Delete();
            _blips.Clear();
        }

        private void Paint()
        {
            var grid = _grid;
            for (int pass = 0; pass < SmoothPasses; pass++) grid = Smooth(grid);
            var rects = Rects(grid);
            // El juego admite pocos iconos: si salen demasiados, se baja a celdas de 200 m.
            if (rects.Count > MaxBlips) rects = Rects(Smooth(Coarsen(grid)), 2);
            foreach (var rect in rects) Add(rect.Col0, rect.Col1, rect.Row0, rect.Row1, rect.Density, rect.Scale);
        }

        private struct Rect { public int Col0, Col1, Row0, Row1, Scale; public Density Density; }

        private static bool IsLine(Density? d) => d == Density.Highway || d == Density.Road;

        /// <summary>Cada celda de área toma el nivel que dominan sus vecinas: quita manchas sueltas y redondea esquinas. Las carreteras (líneas finas) no se tocan.</summary>
        private static Density?[,] Smooth(Density?[,] grid)
        {
            int columns = grid.GetLength(0), rows = grid.GetLength(1);
            var result = (Density?[,])grid.Clone();
            var votes = new Dictionary<Density, int>();
            for (int x = 1; x < columns - 1; x++)
                for (int y = 1; y < rows - 1; y++)
                {
                    var here = grid[x, y];
                    if (here == null || IsLine(here)) continue;
                    votes.Clear();
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            var other = grid[x + dx, y + dy];
                            if ((dx != 0 || dy != 0) && other != null && !IsLine(other))
                                votes[other.Value] = votes.TryGetValue(other.Value, out int v) ? v + 1 : 1;
                        }
                    foreach (var pair in votes)
                        if (pair.Value >= 5 && pair.Key != here.Value) { result[x, y] = pair.Key; break; }
                }
            return result;
        }

        /// <summary>Celdas de 200 m: gana el nivel más alto de las cuatro (la carretera no desaparece).</summary>
        private static Density?[,] Coarsen(Density?[,] grid)
        {
            int columns = grid.GetLength(0) / 2, rows = grid.GetLength(1) / 2;
            var result = new Density?[columns, rows];
            for (int x = 0; x < columns; x++)
                for (int y = 0; y < rows; y++)
                {
                    Density? best = null;
                    for (int dx = 0; dx < 2; dx++)
                        for (int dy = 0; dy < 2; dy++)
                        {
                            var here = grid[x * 2 + dx, y * 2 + dy];
                            if (here != null && (best == null || IsLine(here) && !IsLine(best) || !IsLine(best) && here < best)) best = here;
                        }
                    result[x, y] = best;
                }
            return result;
        }

        // Las celdas vecinas del mismo nivel se funden en rectángulos.
        private static List<Rect> Rects(Density?[,] grid, int scale = 1)
        {
            var list = new List<Rect>();
            int columns = grid.GetLength(0), rows = grid.GetLength(1);
            var open = new Dictionary<(int From, int To, Density Density), int>();
            for (int row = 0; row <= rows; row++)
            {
                var next = new Dictionary<(int From, int To, Density Density), int>();
                if (row < rows)
                    foreach (var run in Runs(grid, row, columns))
                        next[run] = open.TryGetValue(run, out int start) ? start : row;
                foreach (var pair in open)
                    if (!next.ContainsKey(pair.Key))
                        list.Add(new Rect { Col0 = pair.Key.From, Col1 = pair.Key.To, Row0 = pair.Value, Row1 = row, Density = pair.Key.Density, Scale = scale });
                open = next;
            }
            return list;
        }

        private static IEnumerable<(int From, int To, Density Density)> Runs(Density?[,] grid, int row, int columns)
        {
            int from = 0;
            Density? current = null;
            for (int column = 0; column <= columns; column++)
            {
                var here = column < columns ? grid[column, row] : null;
                if (here == current) continue;
                if (current.HasValue) yield return (from, column, current.Value);
                current = here;
                from = column;
            }
        }

        private static Density? Land(int column, int row)
        {
            var at = new Vector3(MinX + (column + 0.5f) * BaseCell, MinY + (row + 0.5f) * BaseCell, 30f);
            if (Zones.Name(at) == Sea) return null;
            // Una carretera que cruce la celda la pinta entera: si no, no se vería.
            var best = Zones.At(at);
            if (best != Density.Country && best != Density.Mountain && best != Density.Empty) return best;
            for (float dx = -50f; dx <= 50f; dx += 50f)
                for (float dy = -50f; dy <= 50f; dy += 50f)
                {
                    var here = Zones.At(at + new Vector3(dx, dy, 0f));
                    if (here == Density.Highway) return here;
                    if (here == Density.Road) best = here;
                }
            return best;
        }

        private void Add(int col0, int col1, int row0, int row1, Density density, int scale)
        {
            float cell = BaseCell * scale;
            float width = (col1 - col0) * cell, height = (row1 - row0) * cell;
            var blip = Function.Call<Blip>(Hash.ADD_BLIP_FOR_AREA,
                MinX + col0 * cell + width / 2f, MinY + row0 * cell + height / 2f, 0f, width, height);
            blip.Color = Tint(density);
            blip.Alpha = Alpha;
            // Las zonas de colores solo se ven en el mapa grande, no en el minimapa.
            Function.Call(Hash.SET_BLIP_DISPLAY, blip, 3);
            blip.Name = "Infectados: " + Label(density);
            blip.IsShortRange = false;
            _blips.Add(blip);
        }

        public static string LevelName(DensityLevel level)
        {
            switch (level)
            {
                case DensityLevel.Low: return "pocos";
                case DensityLevel.Medium: return "medio";
                case DensityLevel.Dangerous: return "peligroso";
                case DensityLevel.VeryHigh: return "muy alto";
                default: return "nadie";
            }
        }

        private static BlipColor Tint(Density density)
        {
            switch (DensitySettings.LevelOf(density))
            {
                case DensityLevel.Low: return (BlipColor)2;
                case DensityLevel.Medium: return (BlipColor)5;
                case DensityLevel.Dangerous: return (BlipColor)17;
                case DensityLevel.VeryHigh: return (BlipColor)1;
                default: return (BlipColor)3;
            }
        }

        private static string Label(Density density) => LevelName(DensitySettings.LevelOf(density));

        private static void Text(string text, float y) => new GTA.UI.TextElement(text, new PointF(10f, y), 0.3f,
            Color.White, GTA.UI.Font.ChaletLondon, GTA.UI.Alignment.Left, true, true).Draw();
    }
}
