using GTA;
using GTA.Math;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Círculo en el minimapa con hasta dónde se oye ahora al jugador. Late: crece de golpe con cada ruido (disparo, claxon) y
    /// se encoge poco a poco; con el coche sigue la velocidad y se encoge progresivamente al frenar.
    /// </summary>
    internal sealed class NoiseRadar
    {
        private const float Minimum = 2f, Step = 1.5f, Grow = 260f, Shrink = 40f;
        private const int RefreshMs = 50;
        private Blip _blip;
        private float _shown, _radius;
        private int _at;

        public void Update(Vector3 at, float target)
        {
            float dt = Game.LastFrameTime;
            if (target >= _radius) _radius = System.Math.Min(target, _radius + Grow * dt);
            else _radius = System.Math.Max(target, _radius - Shrink * dt);
            if (_radius < Minimum) { Clear(); return; }
            if (_blip != null && _blip.Exists()) _blip.Position = at;
            if (Game.GameTime < _at) return;
            if (_blip != null && _blip.Exists() && System.Math.Abs(_radius - _shown) < Step) return;
            _at = Game.GameTime + RefreshMs;
            if (_blip != null && _blip.Exists()) _blip.Delete();
            _blip = World.CreateBlip(at, _radius);
            _blip.Color = BlipColor.Yellow;
            _blip.Alpha = 90;
            _blip.Name = "Ruido";
            _shown = _radius;
        }

        public void Clear()
        {
            if (_blip != null && _blip.Exists()) _blip.Delete();
            _blip = null;
            _shown = _radius = 0f;
        }
    }
}
