using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>En depuración, pinta el mapa de rojo a verde según cuántos infectados admite cada zona.</summary>
    internal sealed class DebugDensity
    {
        private const float MinX = -3800f, MaxX = 4600f, MinY = -4000f, MaxY = 8000f, Cell = 200f;
        private const int Alpha = 100;
        private const string Sea = "OCEANA";

        private readonly List<Blip> _blips = new List<Blip>();

        public void Update(bool on)
        {
            if (!on) Clear();
            else if (_blips.Count == 0) Paint();
        }

        /// <summary>Qué nivel tiene el sitio donde está el jugador, y la leyenda.</summary>
        public void Draw(Vector3 player)
        {
            var density = Zones.At(player);
            Text($"Zona {Zones.Name(player)}: {Label(density)} (cupo {Zones.Quota(player)})", 130f);
            Text("Mapa: ~r~centro  ~o~barrios  ~y~pueblos y carreteras  ~o~autopistas  ~g~campo y montaña (verde oscuro)  ~b~nadie", 148f);
        }

        public void Clear()
        {
            foreach (var blip in _blips) if (blip.Exists()) blip.Delete();
            _blips.Clear();
        }

        // Las celdas vecinas del mismo nivel se funden en rectángulos: el juego admite pocos iconos.
        private void Paint()
        {
            var open = new Dictionary<(int From, int To, Density Density), int>();
            int columns = (int)((MaxX - MinX) / Cell), rows = (int)((MaxY - MinY) / Cell);
            for (int row = 0; row <= rows; row++)
            {
                var next = new Dictionary<(int From, int To, Density Density), int>();
                if (row < rows)
                    foreach (var run in Runs(row, columns))
                        next[run] = open.TryGetValue(run, out int start) ? start : row;
                foreach (var pair in open)
                    if (!next.ContainsKey(pair.Key)) Add(pair.Key, pair.Value, row);
                open = next;
            }
        }

        private static IEnumerable<(int From, int To, Density Density)> Runs(int row, int columns)
        {
            int from = 0;
            Density? current = null;
            for (int column = 0; column <= columns; column++)
            {
                var here = column < columns ? Land(column, row) : null;
                if (here == current) continue;
                if (current.HasValue) yield return (from, column, current.Value);
                current = here;
                from = column;
            }
        }

        private static Density? Land(int column, int row)
        {
            var at = new Vector3(MinX + (column + 0.5f) * Cell, MinY + (row + 0.5f) * Cell, 30f);
            if (Zones.Name(at) == Sea) return null;
            // Una carretera que cruce la celda la pinta entera: si no, no se vería.
            var best = Zones.At(at);
            if (best != Density.Country && best != Density.Mountain && best != Density.Empty) return best;
            for (float dx = -75f; dx <= 75f; dx += 50f)
                for (float dy = -75f; dy <= 75f; dy += 50f)
                {
                    var here = Zones.At(at + new Vector3(dx, dy, 0f));
                    if (here == Density.Highway) return here;
                    if (here == Density.Road) best = here;
                }
            return best;
        }

        private void Add((int From, int To, Density Density) run, int fromRow, int toRow)
        {
            float width = (run.To - run.From) * Cell, height = (toRow - fromRow) * Cell;
            var blip = Function.Call<Blip>(Hash.ADD_BLIP_FOR_AREA,
                MinX + run.From * Cell + width / 2f, MinY + fromRow * Cell + height / 2f, 0f, width, height);
            blip.Color = Tint(run.Density);
            blip.Alpha = Alpha;
            // Las zonas de colores solo se ven en el mapa grande, no en el minimapa.
            Function.Call(Hash.SET_BLIP_DISPLAY, blip, 3);
            blip.Name = "Infectados: " + Label(run.Density);
            _blips.Add(blip);
        }

        private static BlipColor Tint(Density density)
        {
            switch (density)
            {
                case Density.Center: return (BlipColor)1;
                case Density.Urban: return (BlipColor)17;
                case Density.Town: return (BlipColor)5;
                case Density.Highway: return (BlipColor)47;
                case Density.Road: return (BlipColor)5;
                case Density.Country: return (BlipColor)69;
                case Density.Mountain: return (BlipColor)25;
                default: return (BlipColor)3;
            }
        }

        private static string Label(Density density)
        {
            switch (density)
            {
                case Density.Center: return "centro";
                case Density.Urban: return "barrios";
                case Density.Town: return "pueblo";
                case Density.Highway: return "autopista";
                case Density.Road: return "carretera";
                case Density.Country: return "campo";
                case Density.Mountain: return "montaña";
                default: return "nadie";
            }
        }

        private static void Text(string text, float y) => new GTA.UI.TextElement(text, new PointF(10f, y), 0.3f,
            Color.White, GTA.UI.Font.ChaletLondon, GTA.UI.Alignment.Left, true, true).Draw();
    }
}
