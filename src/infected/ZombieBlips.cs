using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Un punto en el minimapa (gris si no te ataca, rojo si va a por ti) solo por cada infectado con cuerpo, vivo y visible,
    /// pegado al personaje y con flechita de rumbo. Los apuntes del censo (sin cuerpo) no se pintan.
    /// </summary>
    internal sealed class ZombieBlips
    {
        private const int EveryMs = 250, MaxBlips = 350;
        private const float Reach = 450f, Scale = 0.6f;

        private readonly Dictionary<int, Blip> _marks = new Dictionary<int, Blip>();
        private int _next, _nextReport;

        public void Update(IEnumerable<InfectedPed> zombies, Vector3 player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + EveryMs;
            var live = zombies.Where(z => !z.IsGone && !z.Kind.IsBreeder && z.Ped.IsVisible && z.Ped.Position.DistanceTo2D(player) < Reach)
                .OrderBy(z => z.Ped.Position.DistanceTo2D(player)).Take(MaxBlips).ToList();
            var handles = new HashSet<int>(live.Select(z => z.Ped.Handle));
            foreach (int gone in _marks.Keys.Where(h => !handles.Contains(h)).ToList()) Drop(gone);
            foreach (var zombie in live) Mark(zombie);
            Report(live.Count);
        }

        // Traza cada 5 s: puntos puestos, infectados con cuerpo y huérfanos (punto de un ped que ya no existe).
        private void Report(int peds)
        {
            if (Game.GameTime < _nextReport) return;
            _nextReport = Game.GameTime + 5000;
            int orphans = _marks.Count(m => m.Value.Exists() && !Function.Call<bool>(Hash.DOES_ENTITY_EXIST, m.Key));
            UltimoRefugio.Diagnostics.Breadcrumb.Step("minimapa: blips=" + _marks.Count + " peds=" + peds + " huerfanos=" + orphans);
        }

        private void Mark(InfectedPed zombie)
        {
            var ped = zombie.Ped;
            // Si el juego se lo quita, se vuelve a poner.
            if (!_marks.TryGetValue(ped.Handle, out var dot) || !dot.Exists())
            {
                UltimoRefugio.Diagnostics.Breadcrumb.Step("blip de infectado " + ped.Handle);
                dot = ped.AddBlip();
                dot.Sprite = BlipSprite.Standard;
                dot.Color = BlipColor.Grey;
                dot.Scale = Scale;
                dot.Name = "Infectado";
                dot.IsShortRange = true;
                // Flechita de rumbo en el propio punto: marca hacia dónde mira cada uno sin ocupar sitio.
                Function.Call(Hash.SHOW_HEADING_INDICATOR_ON_BLIP, dot, true);
                _marks[ped.Handle] = dot;
            }
            // Gris los que no te atacan; rojo los que ya te han visto y van a por ti.
            // Rojo si persigue algo: a ti, o el punto de un ruido que ha oído (curiosidad); gris si no hace nada.
            dot.Color = zombie.Target != null || zombie.Curious ? BlipColor.Red : BlipColor.Grey;
        }

        private void Drop(int handle)
        {
            if (!_marks.TryGetValue(handle, out var dot)) return;
            if (dot.Exists()) dot.Delete();
            _marks.Remove(handle);
        }

        public void Clear()
        {
            foreach (int handle in _marks.Keys.ToList()) Drop(handle);
        }
    }
}
