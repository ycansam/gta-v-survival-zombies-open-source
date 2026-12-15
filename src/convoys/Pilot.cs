using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;

namespace UltimoRefugio.Convoys
{
    /// <summary>Ante un obstáculo suelto, busca hueco a un lado sin salirse de la calzada.</summary>
    internal sealed class Pilot
    {
        private const float Look = 25f, Past = 12f, Nose = 5f, Edge = 1.4f, Speed = 5f;
        private const int Straight = 16777216, LimitMs = 8000;
        private static readonly float[] Sides = { -4f, 4f, -7f, 7f };

        private const int LookMs = 200;
        private readonly Probe _probe;
        private int _until, _next;

        public Pilot(Probe probe) => _probe = probe;

        public List<(Vector3 From, Vector3 To, Color Color)> Rays { get; } = new List<(Vector3, Vector3, Color)>();

        public bool Busy => _until != 0;
        public bool NoWay { get; private set; }
        public Vector3 Aim { get; private set; }
        /// <summary>Dónde está lo que estorba.</summary>
        public Vector3 Obstacle { get; private set; }

        /// <returns>Verdadero cuando acaba de rodear y toca volver a la ruta.</returns>
        public bool Update(Ped driver, Vehicle truck)
        {
            NoWay = false;
            if (Game.GameTime < _next) return false;
            _next = Game.GameTime + LookMs;
            Rays.Clear();
            var forward = Heading(truck);
            var right = new Vector3(forward.Y, -forward.X, 0f);
            var nose = truck.Position + truck.ForwardVector * Nose;
            if (See(nose, nose + forward * Look, out var hit)
                && See(nose + right * Edge, nose + right * Edge + forward * Look, out hit)
                && See(nose - right * Edge, nose - right * Edge + forward * Look, out hit))
            {
                if (!Busy) return false;
                _until = 0;
                return true;
            }
            Obstacle = hit;
            if (Busy && Game.GameTime > _until)
            {
                _until = 0;
                NoWay = true;
                return false;
            }
            foreach (float side in Sides)
            {
                var aim = nose + forward * Look + right * side;
                if (!Function.Call<bool>(Hash.IS_POINT_ON_ROAD, aim.X, aim.Y, aim.Z, truck)) continue;
                if (!See(nose + right * Edge, aim + right * Edge, out _)
                    || !See(nose - right * Edge, aim - right * Edge, out _)
                    || !See(aim, aim + forward * Past, out _)) continue;
                if (!Busy || aim.DistanceTo2D(Aim) > 4f)
                {
                    if (!Busy) _until = Game.GameTime + LimitMs;
                    Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD, driver, truck, aim.X, aim.Y, aim.Z,
                        Speed, 0, truck.Model.Hash, Straight, 2f, 100f);
                    Aim = aim;
                }
                return false;
            }
            _until = 0;
            NoWay = true;
            return false;
        }

        public void Stop() => _until = 0;

        private bool See(Vector3 from, Vector3 to, out Vector3 at)
        {
            bool clear = _probe.Clear(from, to, out at);
            Rays.Add((from, clear ? to : at, clear ? Color.Cyan : Color.Red));
            return clear;
        }

        // La dirección de la calzada, en el sentido del camión; en curva el morro engaña.
        private static Vector3 Heading(Vehicle truck)
        {
            var at = truck.Position;
            var node = new OutputArgument();
            var angle = new OutputArgument();
            var forward = truck.ForwardVector;
            forward.Z = 0f;
            forward.Normalize();
            if (!Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, at.X, at.Y, at.Z, node, angle, 1, 3f, 0))
                return forward;
            var road = Scenario.Roads.Along(angle.GetResult<float>());
            float match = Vector3.Dot(road, forward);
            return match > 0.7f ? road : match < -0.7f ? road * -1f : forward;
        }
    }
}
