using System;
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
        private readonly LampMap _map;
        private readonly List<AmbientLamp> _near = new List<AmbientLamp>();
        private readonly List<int> _mapHits = new List<int>();
        private readonly HashSet<long> _scannedCells = new HashSet<long>();
        private AmbientLamp[] _mapLamps;
        private int _mapSeed, _nextSelect;
        private static readonly Comparison<AmbientLamp> ByDistance = (a, b) => a.Distance2.CompareTo(b.Distance2);

        private readonly LightSplit<AmbientLamp> _split = new LightSplit<AmbientLamp>();
        private static readonly Func<AmbientLamp, float> XOf = l => l.Position.X, YOf = l => l.Position.Y;
        private static readonly Func<AmbientLamp, uint> IdOf = l => l.Id;

        public AmbientLighting(InteriorWatch watch, string folder) { _watch = watch; _map = new LampMap(folder); }

        /// <summary>Luces dibujadas este fotograma.</summary>
        public int Drawn { get; private set; }
        public int Known => _scanner.Count;
        /// <summary>De las elegidas, cuántas son cercanas y cuántas lejanas.</summary>
        public int NearChosen => _split.Near;
        public int FarChosen => _split.Far;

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
            var near = _near;
            near.Clear();
            _scannedCells.Clear();
            foreach (var l in _scanner.Cached)
            {
                bool lampInside = l.Interior != 0;
                if (inside ? l.Interior != _watch.Handle : lampInside) continue;
                if (!inside && outdoor <= 0f) continue;
                l.Distance2 = (l.Position - at).LengthSquared();
                if (l.Distance2 > reach2) continue;
                l.Resolve(lampInside ? _watch.Type : "calle", seed);
                if (l.State != LampState.Dead) near.Add(l);
                if (!lampInside) _scannedCells.Add(DedupeKey(l.Position.X, l.Position.Y));
            }
            if (!inside && outdoor > 0f && Diagnostics.Switches.On("luces_mapa")) AddMapLamps(at, seed, near);
            near.Sort(ByDistance);
            _split.Select(near, _chosen, LightingSettings.NearLights, inside ? 0 : LightingSettings.FarLights, LightingSettings.FarCell, XOf, YOf, IdOf);
        }

        private static long DedupeKey(float x, float y) { return ((long)(int)Math.Floor(x / LightingSettings.MapDedupe) << 32) ^ (uint)(int)Math.Floor(y / LightingSettings.MapDedupe); }

        /// <summary>Suma las lámparas del mapa dentro del alcance, salvo las que ya halló el escáner a menos de MapDedupe metros.</summary>
        private void AddMapLamps(Vector3 at, int seed, List<AmbientLamp> near)
        {
            _map.EnsureLoading();
            if (!_map.Ready) return;
            if (_mapLamps == null || _mapSeed != seed) { _mapLamps = new AmbientLamp[_map.Count]; _mapSeed = seed; }
            _map.Query(at, LightingSettings.DrawOutdoor, _mapHits);
            float wall2 = LightingSettings.MapWallReach * LightingSettings.MapWallReach, d2max = LightingSettings.DrawOutdoor * LightingSettings.DrawOutdoor;
            float cell = LightingSettings.MapDedupe;
            for (int i = 0; i < _mapHits.Count; i++)
            {
                int id = _mapHits[i];
                var p = _map.PositionOf(id);
                float dx = p.X - at.X, dy = p.Y - at.Y, dz = p.Z - at.Z, d2 = dx * dx + dy * dy + dz * dz;
                if (d2 > d2max) continue;
                LampKind kind = _map.KindOf(id);
                if (kind == LampKind.Wall && d2 > wall2) continue;
                if (NearScanned(p.X, p.Y, cell)) continue;
                var lamp = _mapLamps[id] ?? (_mapLamps[id] = new AmbientLamp(p, kind, 0, seed));
                lamp.Distance2 = d2;
                lamp.Resolve("calle", seed);
                if (lamp.State != LampState.Dead) near.Add(lamp);
            }
        }

        private bool NearScanned(float x, float y, float cell)
        {
            if (_scannedCells.Count == 0) return false;
            int cx = (int)Math.Floor(x / cell), cy = (int)Math.Floor(y / cell);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (_scannedCells.Contains(((long)(cx + dx) << 32) ^ (uint)(cy + dy))) return true;
            return false;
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

        public void Reset() { _scanner.Clear(); _chosen.Clear(); _mapLamps = null; }
    }
}
