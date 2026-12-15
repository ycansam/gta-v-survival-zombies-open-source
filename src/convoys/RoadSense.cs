using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    /// <summary>Elige dónde puede aparecer un camión y cierra los tramos por los que no pasa.</summary>
    internal sealed class RoadSense
    {
        private const float Cell = 16f, Width = 6f, Behind = 34f, Ahead = 25f;
        private readonly Func<IEnumerable<Vector3>> _obstacles;
        private readonly HashSet<(int X, int Y)> _closed = new HashSet<(int, int)>();

        public RoadSense(Func<IEnumerable<Vector3>> obstacles) => _obstacles = obstacles;

        /// <summary>Un camión no pasa por ahí: se da por cortado para que busquen otro camino.</summary>
        public void Close(Vector3 at)
        {
            var cell = ((int)Math.Floor(at.X / Cell), (int)Math.Floor(at.Y / Cell));
            if (_closed.Add(cell)) Toggle(cell, at.Z, true);
        }

        public void Restore()
        {
            foreach (var cell in _closed) Toggle(cell, 0f, false);
            _closed.Clear();
        }

        /// <summary>Nodo de calle principal sin cortes, el más cercano a ese punto.</summary>
        public bool Open(Vector3 near, out Vector3 road, out float heading)
        {
            var position = new OutputArgument();
            var direction = new OutputArgument();
            // Indicador 0: solo calzada principal y nunca tramos cerrados.
            bool found = Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING,
                near.X, near.Y, near.Z, position, direction, 0, 3f, 0);
            road = found ? position.GetResult<Vector3>() : Vector3.Zero;
            heading = found ? direction.GetResult<float>() : 0f;
            return found;
        }

        /// <summary>Cabe el camión con su escolta: nada del decorado ni vehículos en su carril.</summary>
        public bool Free(Vector3 road, float heading)
        {
            double angle = heading * Math.PI / 180.0;
            var forward = new Vector3((float)-Math.Sin(angle), (float)Math.Cos(angle), 0f);
            foreach (var at in _obstacles())
            {
                var way = at - road;
                if (Math.Abs(way.Z) > 6f) continue;
                float along = way.X * forward.X + way.Y * forward.Y;
                float side = Math.Abs(way.X * forward.Y - way.Y * forward.X);
                if (along > -Behind && along < Ahead && side < Width) return false;
            }
            for (float step = -Behind; step <= Ahead; step += 10f)
            {
                var spot = road + forward * step;
                if (Function.Call<bool>(Hash.IS_ANY_VEHICLE_NEAR_POINT, spot.X, spot.Y, spot.Z, 4f)) return false;
            }
            return true;
        }

        private static void Toggle((int X, int Y) cell, float height, bool close)
        {
            float x = cell.X * Cell, y = cell.Y * Cell;
            if (close)
                Function.Call(Hash.SET_ROADS_IN_AREA, x, y, height - 8f, x + Cell, y + Cell, height + 8f, false, false);
            else
                Function.Call(Hash.SET_ROADS_BACK_TO_ORIGINAL, x, y, -100f, x + Cell, y + Cell, 1000f, true);
        }
    }
}
