using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Convoys;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Diagnostics
{
    /// <summary>En el mundo: carriles (verde), rayos de los camiones (blanco o rojo) y a dónde apuntan.</summary>
    internal static class DebugLines
    {
        private const float Range = 200f;

        public static void Draw(Vector3 player, Corridors corridors, IReadOnlyList<Convoy> convoys)
        {
            var up = new Vector3(0f, 0f, 0.5f);
            foreach (var corridor in corridors.All.Where(c => c.Line[0].DistanceTo(player) < Range))
                for (int i = 0; i + 1 < corridor.Line.Count; i++)
                {
                    var way = corridor.Line[i + 1] - corridor.Line[i];
                    way.Normalize();
                    var side = new Vector3(-way.Y, way.X, 0f) * Corridor.Half;
                    foreach (var edge in new[] { side, Vector3.Zero, side * -1f })
                        World.DrawLine(corridor.Line[i] + edge + up, corridor.Line[i + 1] + edge + up, Color.Lime);
                }
            foreach (var convoy in convoys.Where(c => c.Plan != null && c.At.DistanceTo(player) < Range * 2f))
                for (float s = convoy.Progress; s + 20f < convoy.Plan.Length && s < convoy.Progress + 300f; s += 20f)
                    World.DrawLine(convoy.Plan.PointAt(s) + up, convoy.Plan.PointAt(s + 20f) + up, Color.Cyan);
            foreach (var body in convoys.Where(c => c.Body != null).Select(c => c.Body))
            {
                foreach (var ray in body.Rays) World.DrawLine(ray.From, ray.To, ray.Color);
                if (body.Aim is Vector3 aim) World.DrawLine(aim, aim + new Vector3(0f, 0f, 5f), Color.Yellow);
            }
        }
    }
}
