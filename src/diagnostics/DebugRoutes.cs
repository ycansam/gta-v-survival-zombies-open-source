using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Convoys;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>En el mapa: los tramos cortados (rojo cerrado, amarillo con paso) y la ruta de cada camión.</summary>
    internal sealed class DebugRoutes
    {
        private const float Range = 3000f, Step = 200f;
        private const int MaxBlips = 120, EveryMs = 4000;

        private readonly List<Blip> _blips = new List<Blip>();
        private int _next;

        public void Update(bool on, Vector3 player, IReadOnlyList<Cut> cuts, IReadOnlyList<Convoy> convoys)
        {
            if (!on)
            {
                Clear();
                return;
            }
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + EveryMs;
            Clear();
            foreach (var cut in cuts.Where(c => c.At.DistanceTo2D(player) < Range).Take(MaxBlips / 2))
            {
                var blip = World.CreateBlip(new Vector3(cut.x, cut.y, 0f), cut.r);
                blip.Color = cut.paso ? BlipColor.Yellow : BlipColor.Red;
                blip.Alpha = 90;
                blip.Name = $"Corte ({cut.tipo})";
                blip.IsShortRange = true;
                _blips.Add(blip);
            }
            foreach (var convoy in convoys.Where(c => c.Plan != null))
                for (float s = convoy.Progress; s < convoy.Plan.Length && s < convoy.Progress + Range && _blips.Count < MaxBlips; s += Step)
                {
                    var blip = World.CreateBlip(convoy.Plan.PointAt(s));
                    blip.Scale = 0.35f;
                    blip.Color = BlipColor.Blue;
                    blip.Name = "Ruta: " + convoy.Cargo.Name;
                    blip.IsShortRange = true;
                    _blips.Add(blip);
                }
        }

        public void Clear()
        {
            foreach (var blip in _blips) if (blip.Exists()) blip.Delete();
            _blips.Clear();
        }
    }
}
