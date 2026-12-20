using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Cada infectado vivo cercano, un punto rojo en el minimapa. Cada punto lleva una flechita de rumbo que marca hacia dónde mira.
    /// </summary>
    internal sealed class ZombieBlips
    {
        private const float DotRange = 260f;
        private const int EveryMs = 250;

        private sealed class Marks
        {
            public Blip Dot;
        }

        private readonly Dictionary<int, Marks> _marks = new Dictionary<int, Marks>();
        private int _next;

        public void Update(IEnumerable<InfectedPed> zombies, Vector3 player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + EveryMs;
            var live = zombies.Where(z => !z.IsGone && z.Ped.Position.DistanceTo2D(player) < DotRange).ToList();
            var handles = new HashSet<int>(live.Select(z => z.Ped.Handle));
            foreach (int gone in _marks.Keys.Where(h => !handles.Contains(h)).ToList()) Drop(gone);
            foreach (var zombie in live)
            {
                var ped = zombie.Ped;
                if (!_marks.TryGetValue(ped.Handle, out var marks)) _marks[ped.Handle] = marks = new Marks();
                // Si el juego se lo quita, se vuelve a poner.
                if (marks.Dot == null || !marks.Dot.Exists())
                {
                    var dot = ped.AddBlip();
                    dot.Sprite = BlipSprite.Standard;
                    dot.Color = BlipColor.Orange;
                    dot.Scale = 0.4f;
                    dot.Name = "Infectado";
                    dot.IsShortRange = true;
                    // Flechita de rumbo en el propio punto: marca hacia dónde mira cada uno sin ocupar sitio.
                    Function.Call(Hash.SHOW_HEADING_INDICATOR_ON_BLIP, dot, true);
                    marks.Dot = dot;
                }
                // Naranja los que no te han visto; rojo los que te persiguen.
                marks.Dot.Color = zombie.Target != null ? BlipColor.Red : BlipColor.Orange;
            }
        }

        private void Drop(int handle)
        {
            if (!_marks.TryGetValue(handle, out var marks)) return;
            if (marks.Dot != null && marks.Dot.Exists()) marks.Dot.Delete();
            _marks.Remove(handle);
        }

        public void Clear()
        {
            foreach (int handle in _marks.Keys.ToList()) Drop(handle);
        }
    }
}
