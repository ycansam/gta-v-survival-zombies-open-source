using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Todos los infectados del mapa cercano, un punto en el minimapa (gris si no te ataca, rojo si va a por ti): los que tienen
    /// cuerpo, con punto pegado al personaje y flechita de rumbo, y los dormidos del censo, con punto en su coordenada.
    /// Así nadie aparece ni desaparece de golpe al cargarse. Solo se crean marcadores, nunca personajes.
    /// </summary>
    internal sealed class ZombieBlips
    {
        private const int EveryMs = 250, MaxBlips = 350;
        private const float Reach = 450f, Scale = 0.6f;

        private sealed class Marks
        {
            public Blip Dot;
        }

        private readonly Dictionary<int, Marks> _marks = new Dictionary<int, Marks>();
        // Punto de cada durmiente sin cuerpo; la clave es el apunte del censo, que al tomar cuerpo sale del bloque.
        private readonly Dictionary<Sleeper, Blip> _sleepers = new Dictionary<Sleeper, Blip>();
        private readonly List<(float Distance, Sleeper Sleeper)> _near = new List<(float, Sleeper)>();
        private readonly HashSet<Sleeper> _wanted = new HashSet<Sleeper>();
        private int _next, _nextReport;

        public void Update(IEnumerable<InfectedPed> zombies, Census census, Vector3 player)
        {
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + EveryMs;
            var live = zombies.Where(z => !z.IsGone && z.Ped.Position.DistanceTo2D(player) < Reach)
                .OrderBy(z => z.Ped.Position.DistanceTo2D(player)).Take(MaxBlips).ToList();
            var handles = new HashSet<int>(live.Select(z => z.Ped.Handle));
            foreach (int gone in _marks.Keys.Where(h => !handles.Contains(h)).ToList()) Drop(gone);
            foreach (var zombie in live) Mark(zombie);
            // Coherente: el punto de un durmiente solo existe donde puede cobrar cuerpo (radio de carga) y mientras quepa
            // bajo el tope real de la horda; si no, el minimapa enseñaría zombis que el jugador nunca verá.
            bool coherent = UltimoRefugio.Diagnostics.Switches.On("minimapa_coherente");
            int room = MaxBlips - live.Count;
            if (coherent)
                room = !UltimoRefugio.Spawning.Pools.HordeRoom ? 0
                    : Math.Min(room, UltimoRefugio.Spawning.Pools.HordeCap - zombies.Count(z => !z.IsGone));
            Sleepers(census, player, room, coherent ? Population.LoadRadius : Reach);
            Report(live.Count);
        }

        // Traza cada 5 s: puntos de cuerpos, puntos de durmientes y huérfanos (punto de un ped que ya no existe).
        private void Report(int peds)
        {
            if (Game.GameTime < _nextReport) return;
            _nextReport = Game.GameTime + 5000;
            int orphans = _marks.Count(m => m.Value.Dot != null && m.Value.Dot.Exists() && !Function.Call<bool>(Hash.DOES_ENTITY_EXIST, m.Key));
            UltimoRefugio.Diagnostics.Breadcrumb.Step("minimapa: blips=" + (_marks.Count + _sleepers.Count) + " peds=" + peds
                + " durmientes=" + _sleepers.Count + " huerfanos=" + orphans);
        }

        private void Mark(InfectedPed zombie)
        {
            var ped = zombie.Ped;
            if (!_marks.TryGetValue(ped.Handle, out var marks)) _marks[ped.Handle] = marks = new Marks();
            // Si el juego se lo quita, se vuelve a poner.
            if (marks.Dot == null || !marks.Dot.Exists())
            {
                UltimoRefugio.Diagnostics.Breadcrumb.Step("blip de infectado " + ped.Handle);
                var dot = ped.AddBlip();
                dot.Sprite = BlipSprite.Standard;
                dot.Color = BlipColor.Grey;
                dot.Scale = Scale;
                dot.Name = "Infectado";
                dot.IsShortRange = true;
                // Flechita de rumbo en el propio punto: marca hacia dónde mira cada uno sin ocupar sitio.
                Function.Call(Hash.SHOW_HEADING_INDICATOR_ON_BLIP, dot, true);
                marks.Dot = dot;
            }
            // Gris los que no te atacan; rojo los que ya te han visto y van a por ti.
            // Rojo si persigue algo: a ti, o el punto de un ruido que ha oído (curiosidad); gris si no hace nada.
            marks.Dot.Color = zombie.Target != null || zombie.Curious ? BlipColor.Red : BlipColor.Grey;
        }

        // Los más cercanos sin cuerpo, hasta completar el tope; los demás puntos se borran.
        private void Sleepers(Census census, Vector3 player, int room, float reach)
        {
            _near.Clear();
            _wanted.Clear();
            if (room > 0)
            {
                foreach (var pair in census.Blocks)
                {
                    if (pair.Value.Waiting.Count == 0 || Census.Middle(pair.Key, player.Z).DistanceTo2D(player) > reach + Census.Size) continue;
                    foreach (var sleeper in pair.Value.Waiting)
                    {
                        float distance = sleeper.At.DistanceTo2D(player);
                        if (distance < reach) _near.Add((distance, sleeper));
                    }
                }
                _near.Sort((a, b) => a.Distance.CompareTo(b.Distance));
                for (int i = 0; i < _near.Count && i < room; i++) _wanted.Add(_near[i].Sleeper);
            }
            int deleted = 0, created = 0;
            foreach (var sleeper in _sleepers.Keys.Where(s => !_wanted.Contains(s)).ToList())
            {
                var blip = _sleepers[sleeper];
                if (blip != null && blip.Exists()) blip.Delete();
                _sleepers.Remove(sleeper);
                deleted++;
            }
            foreach (var sleeper in _wanted)
            {
                if (_sleepers.TryGetValue(sleeper, out var have) && have != null && have.Exists()) continue;
                var blip = World.CreateBlip(sleeper.At);
                blip.Sprite = BlipSprite.Standard;
                blip.Color = BlipColor.Grey;
                blip.Scale = Scale;
                blip.Name = "Infectado";
                blip.IsShortRange = true;
                _sleepers[sleeper] = blip;
                created++;
            }
            if (created + deleted >= 10)
                UltimoRefugio.Diagnostics.Breadcrumb.Step("blips de durmientes +" + created + " -" + deleted);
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
            foreach (var blip in _sleepers.Values) if (blip != null && blip.Exists()) blip.Delete();
            if (_sleepers.Count > 0) UltimoRefugio.Diagnostics.Breadcrumb.Step("blips de durmientes borrados " + _sleepers.Count);
            _sleepers.Clear();
        }
    }
}
