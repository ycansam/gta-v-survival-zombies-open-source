using System.Collections.Generic;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Interiors.Registry;

namespace UltimoRefugio.Lighting
{
    /// <summary>
    /// Iluminación ambiental de mundo abandonado: farolas, semáforos y lámparas reales con estado persistente por posición
    /// (buena, averiada o muerta). El apagón global (Atmosphere) deja el mundo a oscuras; esto repone solo las luces funcionales,
    /// las más cercanas y con tope por fotograma. De día solo luce el interior.
    /// </summary>
    internal sealed class AmbientLighting
    {
        private readonly LampScanner _scanner = new LampScanner();
        private readonly InteriorWatch _watch;
        private readonly List<AmbientLamp> _chosen = new List<AmbientLamp>();
        private int _nextSelect;

        public AmbientLighting(InteriorWatch watch) { _watch = watch; }

        /// <summary>Luces dibujadas este fotograma.</summary>
        public int Drawn { get; private set; }
        public int Known => _scanner.Count;

        public void Frame(Ped player, int seed, bool active)
        {
            Drawn = 0;
            if (!active) return;
            Vector3 at = player.Position;
            _scanner.Update(at, seed);
            if (Game.GameTime >= _nextSelect)
            {
                _nextSelect = Game.GameTime + LightingSettings.SelectMs;
                Select(at, seed);
            }
            float night = OutdoorFactor();
            // Dentro de día luce algo menos; de noche, a plena potencia.
            Drawn = LampRenderer.Draw(_chosen, night, 1f - (1f - LightingSettings.IndoorDayFactor) * (1f - night));
        }

        private void Select(Vector3 at, int seed)
        {
            _chosen.Clear();
            bool inside = _watch.Inside;
            float outdoor = OutdoorFactor();
            float reach = inside ? LightingSettings.DrawIndoor : LightingSettings.DrawOutdoor;
            float reach2 = reach * reach;
            var near = new List<AmbientLamp>();
            foreach (var l in _scanner.Cached)
            {
                bool lampInside = l.Interior != 0;
                if (inside ? l.Interior != _watch.Handle : lampInside) continue;
                if (!inside && outdoor <= 0f) continue;
                l.Distance2 = (l.Position - at).LengthSquared();
                if (l.Distance2 > reach2) continue;
                l.Resolve(lampInside ? _watch.Type : "calle", seed);
                if (l.State != LampState.Dead) near.Add(l);
            }
            near.Sort((a, b) => a.Distance2.CompareTo(b.Distance2));
            for (int i = 0; i < near.Count && i < LightingSettings.MaxLights; i++) _chosen.Add(near[i]);
        }

        /// <summary>0 de día, 1 de noche cerrada, con rampa al atardecer y al amanecer.</summary>
        private static float OutdoorFactor()
        {
            var t = World.CurrentTimeOfDay;
            float h = t.Hours + t.Minutes / 60f;
            if (h >= LightingSettings.DuskFull || h < LightingSettings.DawnStart) return 1f;
            if (h >= LightingSettings.DuskStart) return (h - LightingSettings.DuskStart) / (LightingSettings.DuskFull - LightingSettings.DuskStart);
            if (h < LightingSettings.DawnEnd) return 1f - (h - LightingSettings.DawnStart) / (LightingSettings.DawnEnd - LightingSettings.DawnStart);
            return 0f;
        }

        public void Reset() { _scanner.Clear(); _chosen.Clear(); }
    }
}
