using System;
using System.Linq;
using GTA;
using GTA.Math;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// Qué suelo hay alrededor para maniobrar: celdas de 1 m, libres si el suelo es llano y a la altura de la carretera.
    /// Se muestrea con rayos verticales repartidos en varios ticks.
    /// </summary>
    internal sealed class TurnGrid
    {
        public const int Size = 64;
        private const float CellMeters = 1f, Tolerance = 0.45f, PerTick = 400f;

        private readonly bool[] _free = new bool[Size * Size];
        private readonly Vehicle _truck, _trailer;
        private float _x0, _y0, _ground;
        private int _next, _walls;

        public TurnGrid(Vehicle truck, Vehicle trailer)
        {
            _truck = truck;
            _trailer = trailer;
        }

        public bool Ready { get; private set; }

        /// <summary>Empieza a mirar alrededor de ese punto, con el suelo de la carretera a esa altura.</summary>
        public void Begin(Vector3 center, float groundZ)
        {
            _x0 = center.X - Size * CellMeters / 2f;
            _y0 = center.Y - Size * CellMeters / 2f;
            _ground = groundZ;
            _next = 0;
            _walls = 0;
            Ready = false;
        }

        /// <summary>Un trozo de rayos por tick; verdadero cuando ya está entero.</summary>
        public bool Scan(float lift)
        {
            if (Ready) return true;
            int end = Math.Min(Size * Size, _next + (int)PerTick);
            for (; _next < end; _next++)
            {
                float x = _x0 + (_next % Size + 0.5f) * CellMeters, y = _y0 + (_next / Size + 0.5f) * CellMeters;
                _free[_next] = Level(new Vector3(x, y, _ground + 3f), new Vector3(x, y, _ground - 3f));
            }
            Ready = _next >= Size * Size;
            if (Ready) Diagnostics.StuckLog.Add(new Vector3(_x0 + Size / 2f, _y0 + Size / 2f, _ground), $"giro: rejilla {_free.Count(f => f)} libres de {Size * Size}; {_walls} celdas llanas con algo a la altura del camión (casa, muro, valla)");
            return Ready;
        }

        // Llano y a la altura de la calzada (con un poco de pendiente permitida); el camión y su remolque no cuentan.
        private bool Level(Vector3 from, Vector3 to)
        {
            var hit = World.Raycast(from, to, (IntersectFlags)(1 | 2 | 16), _truck);
            if (!hit.DidHit) return false;
            var entity = hit.HitEntity;
            if (entity != null && (entity.Handle == _truck.Handle || _trailer != null && entity.Handle == _trailer.Handle
                || entity is Ped)) return true;
            float reach = new Vector2(hit.HitPosition.X - _x0 - Size / 2f, hit.HitPosition.Y - _y0 - Size / 2f).Length();
            if (!(Math.Abs(hit.HitPosition.Z - _ground) < Tolerance + 0.08f * reach && hit.SurfaceNormal.Z > 0.7f)) return false;
            // El suelo llano no basta: dentro de una casa o tras un muro también lo hay. Se mira a la altura del camión.
            var wall = World.RaycastCapsule(new Vector3(hit.HitPosition.X, hit.HitPosition.Y, _ground + 1.1f), Vector3.WorldUp, 2.2f, 0.5f, (IntersectFlags)(1 | 16), _truck);
            if (!wall.DidHit || wall.HitEntity != null && (wall.HitEntity.Handle == _truck.Handle || _trailer != null && wall.HitEntity.Handle == _trailer.Handle || wall.HitEntity is Ped)) return true;
            _walls++;
            return false;
        }

        /// <summary>Marca como libre lo que cubre una caja (la postura de partida no puede bloquear la maniobra).</summary>
        public void Free(float x, float y, float angle, float from, float to, float half)
        {
            float c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            for (float u = from; u <= to + 0.01f; u += 0.5f)
                for (float v = -half; v <= half + 0.01f; v += 0.5f)
                {
                    int ix = (int)Math.Floor((x + c * u - s * v - _x0) / CellMeters), iy = (int)Math.Floor((y + s * u + c * v - _y0) / CellMeters);
                    if (ix >= 0 && iy >= 0 && ix < Size && iy < Size) _free[iy * Size + ix] = true;
                }
        }

        /// <summary>Ocupada o fuera de lo mirado.</summary>
        public bool Blocked(float x, float y)
        {
            int ix = (int)Math.Floor((x - _x0) / CellMeters), iy = (int)Math.Floor((y - _y0) / CellMeters);
            return ix < 0 || iy < 0 || ix >= Size || iy >= Size || !_free[iy * Size + ix];
        }
    }
}
