using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Decor
{
    /// <summary>Props pequeños empujables: se congelan al quedar quietos y lejos, y se sueltan al acercarse.</summary>
    internal sealed class MobileProps
    {
        private const int SweepMs = 2000;
        private const float FreezeFrom = 60f, ThawBelow = 40f, Still = 0.05f;

        private readonly List<Prop> _props = new List<Prop>();
        private int _next;

        public int Count => _props.Count;

        public void Add(Prop prop) => _props.Add(prop);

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
                if (p.IsPositionFrozen)
                {
                    if (d < ThawBelow) p.IsPositionFrozen = false;
                }
                else if (d > FreezeFrom && p.Velocity.Length() < Still) p.IsPositionFrozen = true;
            }
        }
    }
}
