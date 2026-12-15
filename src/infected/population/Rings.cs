using System;
using System.Collections.Generic;
using GTA.Math;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Infected
{
    /// <summary>Reparte los cuerpos por distancia para que se vea gente cerca, a media calle y al fondo.</summary>
    internal static class Rings
    {
        private const float Near = 90f, Middle = 160f;
        private static readonly int[] Percent = { 45, 35, 20 };

        private static int Of(float distance) => distance < Near ? 0 : distance < Middle ? 1 : 2;

        public static int[] Count(IEnumerable<InfectedPed> horde, Vector3 player)
        {
            var counts = new int[Percent.Length];
            foreach (var member in horde)
                if (!member.IsGone) counts[Of(member.Ped.Position.DistanceTo2D(player))]++;
            return counts;
        }

        public static bool Full(int[] counts, float distance) =>
            counts[Of(distance)] >= Pools.HordeCap * Percent[Of(distance)] / 100;

        public static void Add(int[] counts, float distance) => counts[Of(distance)]++;

        /// <summary>Menor, antes: cerca y, a igualdad, por delante de la cámara.</summary>
        public static float Score(Vector3 at, Vector3 player, Vector3 forward)
        {
            var way = at - player;
            float distance = (float)Math.Sqrt(way.X * way.X + way.Y * way.Y);
            float ahead = distance < 1f ? 0f : (way.X * forward.X + way.Y * forward.Y) / distance;
            return distance - 30f * Math.Max(0f, ahead);
        }
    }
}
