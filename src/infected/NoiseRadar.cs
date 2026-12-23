using GTA;
using GTA.Math;

namespace UltimoRefugio.Infected
{
    /// <summary>
    /// Círculo en el minimapa con un alcance real del jugador (ruido o vista). Sin animación: cambia de tamaño de golpe y solo
    /// cuando el alcance varía de verdad.
    /// </summary>
    internal sealed class NoiseRadar
    {
        private const float Minimum = 2f, Step = 4f;
        private const int RefreshMs = 200;
        private readonly BlipColor _color;
        private readonly string _name;
        private readonly int _alpha;
        private Blip _blip;
        private float _shown;
        private int _at;

        public NoiseRadar(BlipColor color, string name, int alpha)
        {
            _color = color;
            _name = name;
            _alpha = alpha;
        }

        public void Update(Vector3 at, float radius)
        {
            if (radius < Minimum) { Clear(); return; }
            bool alive = _blip != null && _blip.Exists();
            if (alive) _blip.Position = at;
            if (alive && (Game.GameTime < _at || System.Math.Abs(radius - _shown) < Step)) return;
            _at = Game.GameTime + RefreshMs;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("blip de radio " + (int)radius + " " + _name);
            // El nuevo se crea antes de borrar el viejo para que no parpadee.
            var next = World.CreateBlip(at, radius);
            next.Color = _color;
            next.Alpha = _alpha;
            next.Name = _name;
            if (alive) _blip.Delete();
            _blip = next;
            _shown = radius;
        }

        public void Clear()
        {
            if (_blip != null && _blip.Exists()) _blip.Delete();
            _blip = null;
            _shown = 0f;
        }
    }
}
