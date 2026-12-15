using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Scenario
{
    /// <summary>Recorre una carretera nodo a nodo para poder llenarla siguiendo sus curvas.</summary>
    internal static class RoadPath
    {
        private const float Probe = 24f, SameNode = 8f, SharpTurn = 0.6f;

        /// <summary>El nodo de autopista más cercano; si no hay, la calle más cercana.</summary>
        public static bool Start(Vector3 near, out Vector3 node, out float heading)
        {
            var position = new OutputArgument();
            var direction = new OutputArgument();
            var lanes = new OutputArgument();
            for (int nth = 1; nth <= 40; nth++)
            {
                if (!Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING, near.X, near.Y, near.Z,
                        nth, position, direction, lanes, 1, 3f, 0f)) break;
                node = position.GetResult<Vector3>();
                heading = direction.GetResult<float>();
                if (Wrecks.OnHighway(node)) return true;
            }
            return Spawn.Road(near, out node, out heading);
        }

        /// <summary>Puntos de la carretera a partir del nodo, avanzando hacia donde indica la dirección.</summary>
        public static List<Vector3> Follow(Vector3 start, Vector3 direction, float length)
        {
            var points = new List<Vector3> { start };
            float walked = 0f;
            var last = start;
            while (walked < length)
            {
                var next = Vector3.Zero;
                // Si el nodo más cercano es el mismo, se tantea más lejos.
                for (float reach = Probe; reach <= Probe * 3f; reach += Probe / 2f)
                {
                    if (!Spawn.Road(last + direction * reach, out var node, out _)) break;
                    var step = node - last;
                    if (step.Length() < SameNode) continue;
                    step.Normalize();
                    if (Vector3.Dot(step, direction) < SharpTurn) continue;
                    next = node;
                    break;
                }
                if (next == Vector3.Zero) break;
                walked += last.DistanceTo(next);
                direction = next - last;
                direction.Normalize();
                points.Add(next);
                last = next;
            }
            return points;
        }
    }
}
