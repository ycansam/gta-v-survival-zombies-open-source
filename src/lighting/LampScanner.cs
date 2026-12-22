using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Lighting
{
    /// <summary>
    /// Localiza las luces reales del mapa con GET_CLOSEST_OBJECT_OF_TYPE (devuelve un objeto por llamada, también los estáticos del mapa),
    /// consultando una rejilla alrededor del jugador y repartiendo las llamadas entre fotogramas. Guarda las halladas en caché.
    /// </summary>
    internal sealed class LampScanner
    {
        private readonly Dictionary<long, AmbientLamp> _cache = new Dictionary<long, AmbientLamp>();
        private Vector3 _origin;
        private int _job = -1, _nextScan;
        private readonly int _models = LampModels.All.Count;
        private readonly int _side = LightingSettings.GridHalf * 2 + 1;

        public IEnumerable<AmbientLamp> Cached => _cache.Values;
        public int Count => _cache.Count;

        public void Update(Vector3 player, int seed)
        {
            if (_job < 0)
            {
                bool moved = (player - _origin).LengthSquared() > LightingSettings.RescanMoved * LightingSettings.RescanMoved;
                if (Game.GameTime < _nextScan && !moved) return;
                _origin = player;
                _job = 0;
                Forget(player);
            }
            int total = _side * _side * _models;
            for (int i = 0; i < LightingSettings.QueriesPerFrame && _job < total; i++, _job++) Query(_job, seed);
            if (_job >= total)
            {
                _job = -1;
                _nextScan = Game.GameTime + LightingSettings.RescanMs;
            }
        }

        private void Query(int job, int seed)
        {
            int model = job % _models, cell = job / _models;
            float x = _origin.X + (cell % _side - LightingSettings.GridHalf) * LightingSettings.GridSpacing;
            float y = _origin.Y + (cell / _side - LightingSettings.GridHalf) * LightingSettings.GridSpacing;
            var entry = LampModels.All[model];
            int handle = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, x, y, _origin.Z, LightingSettings.QueryRadius, entry.Hash, false, false, false);
            if (handle == 0) return;
            Vector3 at = Function.Call<Vector3>(Hash.GET_ENTITY_COORDS, handle, true);
            long key = ((long)(int)(at.X * 2f) & 0xFFFFF) << 42 | ((long)(int)(at.Y * 2f) & 0xFFFFF) << 21 | ((long)(int)(at.Z * 2f) & 0x1FFFFF);
            if (_cache.ContainsKey(key) || _cache.Count >= LightingSettings.CacheCap) return;
            _cache[key] = new AmbientLamp(at, entry.Kind, Indoors.At(at), seed);
        }

        private void Forget(Vector3 player)
        {
            float far2 = LightingSettings.Forget * LightingSettings.Forget;
            List<long> gone = null;
            foreach (var pair in _cache)
                if ((pair.Value.Position - player).LengthSquared() > far2) (gone ?? (gone = new List<long>())).Add(pair.Key);
            if (gone != null) foreach (long k in gone) _cache.Remove(k);
        }

        public void Clear() { _cache.Clear(); _job = -1; }
    }
}
