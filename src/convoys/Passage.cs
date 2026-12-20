using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Convoys
{
    /// <summary>Cruza un carril libre siguiendo su línea, despacio y sin depender de la IA de tráfico.</summary>
    internal sealed class Passage
    {
        private const float Lead = 18f, Tail = 22f, Speed = 8f;
        private const int Straight = 16777216;

        private Corridor _corridor;
        private int _sign;
        private Vector3 _ordered;

        public bool Active => _corridor != null;
        public Vector3 Aim => _ordered;

        public void Begin(Corridor corridor, int sign)
        {
            _corridor = corridor;
            _sign = sign;
            _ordered = Vector3.Zero;
        }

        public void Stop() => _corridor = null;

        /// <summary>Tras una marcha atrás hay que volver a dar la orden.</summary>
        public void Reorder() => _ordered = Vector3.Zero;

        /// <returns>Verdadero cuando ya ha salido, remolque incluido.</returns>
        public bool Update(Orders orders, Vehicle truck)
        {
            float s = _corridor.Along(truck.Position + truck.ForwardVector * 4f, out _);
            if (_sign > 0 ? s > _corridor.Length + Tail : s < -Tail)
            {
                _corridor = null;
                return true;
            }
            var aim = _corridor.PointAt(s + _sign * Lead);
            if (aim.DistanceTo2D(_ordered) < 5f) return false;
            _ordered = aim;
            orders.Path(aim, Speed);
            return false;
        }
    }
}
