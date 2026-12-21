using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Decor
{
    /// <summary>
    /// Revisa sin parar la vegetación baja cercana y la vuelve a apoyar en el suelo real: cuando se creó, el suelo
    /// podía no estar cargado y la pieza quedó a la altura calculada de antemano (flotando). Poco trabajo por ciclo.
    /// </summary>
    internal sealed class GroundAudit
    {
        private const int EveryMs = 1000, PerCycle = 16, Cap = 1500;
        private const float Within = 55f, Tolerance = 0.06f, MaxStep = 2.5f;

        private readonly List<(Prop Prop, Settling Info)> _items = new List<(Prop, Settling)>();
        private int _next, _cursor;

        public int Fixed { get; private set; }

        public void Add(Prop prop, Settling info)
        {
            if (_items.Count >= Cap) _items.RemoveAt(0);
            _items.Add((prop, info));
        }

        public void Clear() => _items.Clear();

        private int _traced;

        public void Update(Vector3 player, int now)
        {
            if (now < _next || _items.Count == 0) return;
            _next = now + EveryMs;
            for (int step = 0; step < PerCycle && _items.Count > 0; step++)
            {
                if (_cursor >= _items.Count) _cursor = 0;
                var (prop, info) = _items[_cursor];
                if (prop == null || !prop.Exists())
                {
                    _items.RemoveAt(_cursor);
                    continue;
                }
                _cursor++;
                var at = prop.Position;
                if (at.DistanceTo2D(player) > Within) continue;
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
                if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, prop)) continue;
                float ground = World.GetGroundHeight(new Vector3(at.X, at.Y, at.Z + 4f));
                if (ground == 0f || System.Math.Abs(ground - at.Z) > MaxStep) continue;
                float wanted = GroundFit.Z(at.X, at.Y, ground, info.Heading, info.Lo, info.Hi);
                if (_traced < 60)
                {
                    _traced++;
                    var c = System.Globalization.CultureInfo.InvariantCulture;
                    UltimoRefugio.Diagnostics.StuckLog.Trace(string.Format(c, "suelo-hierba m={0} loZ={1:0.00} hiZ={2:0.00} z={3:0.00} gz={4:0.00} gap={5:0.00} fijar={6:0.00}",
                        prop.Model.Hash, info.Lo.Z, info.Hi.Z, at.Z, ground, at.Z - ground, wanted));
                }
                if (System.Math.Abs(wanted - at.Z) <= Tolerance) continue;
                UltimoRefugio.Diagnostics.Breadcrumb.Step("reapoyar decorado a " + wanted);
                prop.PositionNoOffset = new Vector3(at.X, at.Y, wanted);
                Fixed++;
            }
        }
    }
}
