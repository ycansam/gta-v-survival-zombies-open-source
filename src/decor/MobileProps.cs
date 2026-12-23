using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Decor
{
    /// <summary>Props pequeños empujables: se congelan al quedar quietos y lejos, y se sueltan al acercarse.</summary>
    internal sealed class MobileProps
    {
        private const int SweepMs = 2000;
        private const float FreezeFrom = 60f, ThawBelow = 40f, Still = 0.05f, PushedFrom = 1.5f, PushReach = 30f;

        private readonly List<Prop> _props = new List<Prop>();
        private int _next;

        private readonly Dictionary<int, (Vector3 At, string Id)> _origin = new Dictionary<int, (Vector3, string)>();

        public int Count => _props.Count;

        /// <summary>Recibe un prop apartado de su sitio y el id estable de ese sitio; verdadero si pasa a recordarse.</summary>
        public System.Func<Prop, string, bool> Pushed { get; set; }

        public void Add(Prop prop, string id)
        {
            _props.Add(prop);
            _origin[prop.Handle] = (prop.Position, id);
        }

        public void Update(Vector3 player, int now)
        {
            if (now < _next) return;
            _next = now + SweepMs;
            for (int i = _props.Count - 1; i >= 0; i--)
            {
                var p = _props[i];
                if (p == null || !p.Exists())
                {
                    _props.RemoveAt(i);
                    continue;
                }
                float d = p.Position.DistanceTo(player);
                if (d < PushReach && !p.IsPositionFrozen && _origin.TryGetValue(p.Handle, out var origin)
                    && p.Position.DistanceTo2D(origin.At) > PushedFrom && Pushed != null && Pushed(p, origin.Id))
                {
                    _origin.Remove(p.Handle);
                    _props.RemoveAt(i);
                    continue;
                }
                if (p.IsPositionFrozen)
                {
                    if (d < ThawBelow) p.IsPositionFrozen = false;
                }
                else if (d > FreezeFrom && p.Velocity.Length() < Still) p.IsPositionFrozen = true;
            }
        }
    }
}
