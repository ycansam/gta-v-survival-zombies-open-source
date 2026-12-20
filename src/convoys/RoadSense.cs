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

        private readonly Func<Vector3, float, bool> _parked;

        /// <param name="parked">Hay un coche aparcado de la partida (aunque aún no haya aparecido) cerca de un punto.</param>
        public RoadSense(Func<IEnumerable<Vector3>> obstacles, Func<Vector3, float, bool> parked)
        {
            _obstacles = obstacles;
            _parked = parked;
        }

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

        /// <summary>
        /// Dónde ponerlo sobre la ruta: el nodo del juego cercano que va en su misma carretera y sentido, o el propio punto de la
        /// ruta. Nunca otra carretera: lo que no encaja con la ruta no se usa.
        /// </summary>
        public Vector3 OnPlan(Vector3 p, Vector3 tangent)
        {
            var road = p;
            for (int n = 1; n <= 6; n++)
            {
                var position = new OutputArgument();
                var direction = new OutputArgument();
                var lanes = new OutputArgument();
                if (!Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING, p.X, p.Y, p.Z, n, position, direction, lanes, 1, 3f, 0f)) break;
                var q = position.GetResult<Vector3>();
                var off = q - p;
                off.Z = 0f;
                float lateral = Math.Abs(off.X * tangent.Y - off.Y * tangent.X);
                if (off.Length() > 8f || lateral > 6f || Math.Abs(q.Z - p.Z) > 4f) continue;
                double a = direction.GetResult<float>() * Math.PI / 180.0;
                if (Math.Abs(-Math.Sin(a) * tangent.X + Math.Cos(a) * tangent.Y) < 0.819) continue;
                road = q;
                break;
            }
            // Carril derecho.
            return road + new Vector3(tangent.Y, -tangent.X, 0f) * 2f;
        }

        /// <summary>Como <see cref="Open(Vector3, out Vector3, out float)"/>, pero en el carril que va hacia <paramref name="way"/>.</summary>
        public bool Open(Vector3 near, Vector3 way, out Vector3 road, out float heading)
        {
            bool first = Open(near, out road, out heading);
            if (!first) return false;
            var start = road;
            for (int n = 1; n <= 8; n++)
            {
                var position = new OutputArgument();
                var direction = new OutputArgument();
                var lanes = new OutputArgument();
                if (!Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING, near.X, near.Y, near.Z, n, position, direction, lanes, 1, 3f, 0f))
                    break;
                var spot = position.GetResult<Vector3>();
                if (spot.DistanceTo2D(start) > 14f) continue;
                float h = direction.GetResult<float>();
                double angle = h * Math.PI / 180.0;
                if (way.X * -Math.Sin(angle) + way.Y * Math.Cos(angle) < 0.5) continue;
                road = spot;
                heading = h;
                return true;
            }
            return true;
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
        public bool Free(Vector3 road, float heading, ICollection<int> ignore = null)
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
                bool near = ignore == null ? Function.Call<bool>(Hash.IS_ANY_VEHICLE_NEAR_POINT, spot.X, spot.Y, spot.Z, 6f)
                    : World.GetNearbyVehicles(spot, 6f).Any(v => !ignore.Contains(v.Handle));
                if (near || _parked(spot, 10f)) return false;
            }
            return Clear(road, forward);
        }

        // Ninguna piedra, poste ni prop del mapa a la altura del parachoques en todo el largo del conjunto.
        private static bool Clear(Vector3 road, Vector3 forward)
        {
            var right = new Vector3(forward.Y, -forward.X, 0f);
            for (float step = -Behind; step < Ahead; step += 10f)
                foreach (float side in new[] { -1.3f, 0f, 1.3f })
                    foreach (float height in new[] { 0.45f, 1.5f })
                    {
                        var from = road + forward * step + right * side + new Vector3(0f, 0f, height);
                        var hit = World.Raycast(from, from + forward * 10f, (IntersectFlags)(1 | 16));
                        if (hit.DidHit && hit.SurfaceNormal.Z <= 0.8f) return false;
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
