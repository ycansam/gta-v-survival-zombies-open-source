using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Decor
{
    /// <summary>Cómo asentar una pieza creada lejos (ligeramente hundida) cuando el jugador se acerque.</summary>
    internal sealed class Settling
    {
        public bool Mobile, Flat, Soft, Far;
        public float MinZ, Radius, Heading;
        public GTA.Math.Vector3 Lo, Hi;
    }

    /// <summary>Piezas creadas lejos, sin colisión de calle cargada: al acercarse el jugador se apoyan en el suelo real.</summary>
    internal sealed class SettleQueue
    {
        private const int EveryMs = 400, PerCycle = 6;
        private const float Within = 80f, Sink = 0.12f;

        private readonly List<(Prop Prop, Settling Info)> _items = new List<(Prop, Settling)>();
        private int _next;

        public int Settled { get; private set; }

        public int Pending => _items.Count;

        public void Add(Prop prop, Settling info) => _items.Add((prop, info));

        public void Clear() => _items.Clear();

        public static float SunkZ(float groundZ, float minZ) => groundZ - minZ - Sink;

        public void Update(Vector3 player, int now)
        {
            if (now < _next) return;
            _next = now + EveryMs;
            int done = 0;
            for (int i = _items.Count - 1; i >= 0 && done < PerCycle; i--)
            {
                var (prop, info) = _items[i];
                if (prop == null || !prop.Exists())
                {
                    _items.RemoveAt(i);
                    continue;
                }
                var at = prop.Position;
                if (at.DistanceTo2D(player) >= Within) continue;
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
                if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, prop)) continue;
                Settle(prop, info, at);
                _items.RemoveAt(i);
                Settled++;
                done++;
            }
        }

        private static void Settle(Prop prop, Settling info, Vector3 at)
        {
            UltimoRefugio.Diagnostics.Breadcrumb.Step("asentar decorado " + prop.Handle);
            prop.IsPositionFrozen = false;
            if (info.Soft)
            {
                float ref0 = World.GetGroundHeight(new Vector3(at.X, at.Y, at.Z + 4f));
                prop.PositionNoOffset = new Vector3(at.X, at.Y, GroundFit.Z(at.X, at.Y, ref0 != 0f ? ref0 : at.Z, info.Heading, info.Lo, info.Hi));
            }
            else if (info.Flat) Function.Call(Hash.PLACE_OBJECT_ON_GROUND_PROPERLY, prop);
            else
            {
                float ground = World.GetGroundHeight(new Vector3(at.X, at.Y, at.Z + 5f));
                if (ground != 0f) prop.PositionNoOffset = new Vector3(at.X, at.Y, ground - info.MinZ);
            }
            prop.IsPositionFrozen = !info.Mobile;
        }
    }
}
