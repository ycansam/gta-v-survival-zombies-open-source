using System;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    /// <summary>Un rayo del camión: ve mapa (casas, muros), objetos y vehículos, y descarta el suelo y lo propio.</summary>
    internal sealed class Probe
    {
        // Mapa, vehículos y objetos.
        private const IntersectFlags Solid = (IntersectFlags)(1 | 2 | 16);

        /// <summary>Rayos que se pueden lanzar en este tick de conducción, entre todos los camiones.</summary>
        public static int Budget;

        private readonly Vehicle _truck;
        private readonly Vehicle _trailer;
        private readonly Func<int> _escort, _second;

        public Probe(Vehicle truck, Vehicle trailer, Func<int> escort, Func<int> second = null)
        {
            _truck = truck;
            _trailer = trailer;
            _escort = escort;
            _second = second ?? (() => 0);
            var min = new OutputArgument();
            var max = new OutputArgument();
            Function.Call(Hash.GET_MODEL_DIMENSIONS, truck.Model.Hash, min, max);
            Floor = -min.GetResult<Vector3>().Z;
        }

        /// <summary>Metros del centro del modelo al suelo.</summary>
        public float Floor { get; }

        /// <summary>Desplazamiento en Z respecto al centro del camión para quedar a esa altura sobre el suelo.</summary>
        public float Lift(float aboveGround) => aboveGround - Floor;

        internal struct Hit
        {
            public bool Blocked, Moving, Pushable, Skipped;
            public Vector3 At;
            public Entity Entity;
        }

        /// <summary>Lanza un rayo gastando presupuesto; sin él no ve nada.</summary>
        public Hit Cast(Vector3 from, Vector3 to)
        {
            if (Budget <= 0) return new Hit { At = to, Skipped = true };
            Budget--;
            return Raw(from, to);
        }

        /// <summary>Lanza un rayo sin tocar el presupuesto.</summary>
        public Hit Raw(Vector3 from, Vector3 to)
        {
            var result = World.Raycast(from, to, Solid, _truck);
            if (!result.DidHit) return new Hit { At = to };
            var entity = result.HitEntity;
            if (entity == null)
            {
                // El suelo y los bordillos no estorban.
                if (result.SurfaceNormal.Z > 0.8f || result.HitPosition.Z < from.Z - 0.4f)
                    return new Hit { At = to };
                return new Hit { Blocked = true, At = result.HitPosition };
            }
            if (entity is Ped || IsOwn(entity)) return new Hit { At = to };
            var kind = Classifier.Of(entity);
            return new Hit { Blocked = true, Moving = kind == Mobility.Moving, Pushable = kind == Mobility.Pushable, At = result.HitPosition, Entity = entity };
        }

        /// <summary>Compatibilidad con quien mira a dos alturas y no cuenta lo que ya se mueve.</summary>
        public bool Clear(Vector3 from, Vector3 to, out Vector3 at)
        {
            at = to;
            foreach (float height in new[] { Lift(0.5f), Lift(1.6f) })
            {
                var up = new Vector3(0f, 0f, height);
                var hit = Raw(from + up, to + up);
                if (!hit.Blocked || hit.Moving) continue;
                at = hit.At;
                return false;
            }
            return true;
        }

        private bool IsOwn(Entity entity) => entity.Handle == _truck.Handle
            || _trailer != null && entity.Handle == _trailer.Handle
            || entity.Handle == _escort() || entity.Handle == _second() || entity.IsAttachedTo(_truck);
    }
}
