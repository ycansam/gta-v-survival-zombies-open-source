using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Camps
{
    /// <summary>De noche, cada recinto se ve iluminado: hoguera en el centro, focos dentro y en la entrada.</summary>
    internal static class CampLights
    {
        private const float Visible = 220f;
        private const int Dusk = 19, Dawn = 7;

        /// <summary>Se llama en cada fotograma: las luces solo duran uno.</summary>
        public static void Draw(Ped player, IEnumerable<Enclosure> camps)
        {
            int hour = World.CurrentTimeOfDay.Hours;
            if (hour < Dusk && hour >= Dawn) return;
            foreach (var camp in camps)
            {
                // Las fortalezas tienen sus propias luces (TownLights).
                if (camp.Radius >= Config.StrongholdSettings.Radius) continue;
                if (camp.Center.DistanceTo2D(player.Position) > Visible + camp.Radius) continue;
                float flicker = (float)Math.Sin(Game.GameTime / 90.0) * 0.6f + (float)Math.Sin(Game.GameTime / 37.0) * 0.4f;
                Light(camp.Center, 1.2f, 255, 140, 50, 14f, 4f + flicker);
                // Cuatro focos repartidos, más altos y más blancos.
                for (int i = 0; i < 4; i++)
                {
                    double angle = i * Math.PI / 2 + Math.PI / 4;
                    var at = camp.Center + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * (camp.Radius * 0.6f);
                    Light(at, 4.5f, 255, 225, 180, camp.Radius * 0.9f, 2.5f);
                }
                foreach (var (from, to) in camp.Gates) Light((from + to) * 0.5f, 4f, 255, 245, 220, 16f, 5f);
            }
        }

        private static void Light(Vector3 at, float height, int r, int g, int b, float range, float intensity) =>
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, at.X, at.Y, at.Z + height, r, g, b, range, intensity);
    }
}
