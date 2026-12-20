using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Convoys;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>En el mapa: los tramos cortados (rojo cerrado, amarillo con paso) y la ruta de cada camión.</summary>
    internal sealed class DebugRoutes
    {
        private const float Range = 3000f, Step = 200f;
        private const int MaxBlips = 120, CutsMs = 3000, PointsMs = 3000;

        private readonly List<Blip> _cuts = new List<Blip>();
        private readonly List<Blip> _points = new List<Blip>();
        private int _nextCuts, _nextPoints;

        public void Update(bool on, Vector3 player, IReadOnlyList<Cut> cuts, IReadOnlyList<Convoy> convoys)
        {
            if (!on)
            {
                Clear();
                return;
            }
            if (Game.GameTime >= _nextCuts)
            {
                _nextCuts = Game.GameTime + CutsMs;
                Remake(cuts, player);
            }
            if (Game.GameTime < _nextPoints) return;
            _nextPoints = Game.GameTime + PointsMs;
            // Los puntos de la ruta se reutilizan: solo cambian de sitio.
            int used = 0;
            foreach (var convoy in convoys.Where(c => c.Plan != null))
                for (float s = convoy.Progress; s < convoy.Plan.Length && s < convoy.Progress + Range && used < MaxBlips / 2; s += Step)
                {
                    if (used == _points.Count)
                    {
                        var blip = World.CreateBlip(convoy.Plan.PointAt(s));
                        blip.Scale = 0.35f;
                        blip.Color = BlipColor.Blue;
                        blip.IsShortRange = true;
                        _points.Add(blip);
                    }
                    _points[used].Position = convoy.Plan.PointAt(s);
                    _points[used].Name = "Ruta: " + convoy.Cargo.Name;
                    used++;
                }
            while (_points.Count > used)
            {
                var last = _points[_points.Count - 1];
                if (last.Exists()) last.Delete();
                _points.RemoveAt(_points.Count - 1);
            }
        }

        // Las zonas cortadas casi no cambian y solo se ven en el mapa grande.
        private void Remake(IReadOnlyList<Cut> cuts, Vector3 player)
        {
            foreach (var blip in _cuts) if (blip.Exists()) blip.Delete();
            _cuts.Clear();
            foreach (var cut in cuts.Where(c => c.At.DistanceTo2D(player) < Range).Take(MaxBlips / 2))
            {
                var blip = World.CreateBlip(new Vector3(cut.x, cut.y, 0f), cut.r);
                blip.Color = cut.paso ? BlipColor.Yellow : BlipColor.Red;
                blip.Alpha = 90;
                Function.Call(Hash.SET_BLIP_DISPLAY, blip, 3);
                blip.Name = $"Corte ({cut.tipo})";
                blip.IsShortRange = true;
                _cuts.Add(blip);
            }
        }

        public void Clear()
        {
            foreach (var blip in _cuts.Concat(_points)) if (blip.Exists()) blip.Delete();
            _cuts.Clear();
            _points.Clear();
        }
    }
}
