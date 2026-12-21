using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Decor
{
    /// <summary>
    /// Revisa UNA SOLA VEZ cada pieza de vegetación baja cercana y la apoya en el suelo real: cuando se creó, el suelo
    /// podía no estar cargado y la pieza quedó a la altura calculada de antemano (flotando). Al medir el suelo se ajusta
    /// y sale de la lista; si el suelo aún no está cargado se reintenta (hasta MaxTries). Poco trabajo por ciclo.
    /// </summary>
    internal sealed class GroundAudit
    {
        private const int EveryMs = 1000, PerCycle = 16, Cap = 1500, MaxTries = 20;
        private const float Within = 55f, Tolerance = 0.06f, MaxStep = 2.5f;

        private sealed class Entry
        {
            public Prop Prop;
            public Settling Info;
            public int Tries;
        }

        private readonly List<Entry> _items = new List<Entry>();
        private int _next, _cursor;

        public int Fixed { get; private set; }

        public void Add(Prop prop, Settling info)
        {
            if (_items.Count >= Cap) _items.RemoveAt(0);
            _items.Add(new Entry { Prop = prop, Info = info });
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
                var entry = _items[_cursor];
                var prop = entry.Prop;
                var info = entry.Info;
                if (prop == null || !prop.Exists())
                {
                    _items.RemoveAt(_cursor);
                    continue;
                }
                var at = prop.Position;
                if (at.DistanceTo2D(player) > Within) { _cursor++; continue; }
                if (++entry.Tries > MaxTries) { _items.RemoveAt(_cursor); continue; }
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
                if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, prop)) { _cursor++; continue; }
                float ground = World.GetGroundHeight(new Vector3(at.X, at.Y, at.Z + 4f));
                if (ground == 0f || System.Math.Abs(ground - at.Z) > MaxStep) { _cursor++; continue; }
                // Suelo medido: se ajusta esta única vez y la pieza sale de la lista.
                _items.RemoveAt(_cursor);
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
