using System;
using System.Linq;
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
        public static int Draw(Ped player, IEnumerable<Enclosure> camps, IEnumerable<Vector3> extra)
        {
            int hour = World.CurrentTimeOfDay.Hours;
            if (hour < Dusk && hour >= Dawn) return 0;
            int drawn = 0;
            var list = camps.ToList();
            foreach (var point in extra)
            {
                // Refugio propio y campamentos sin recinto: hoguera y dos focos; si ya hay un recinto encima, ese los ilumina.
                if (point.DistanceTo2D(player.Position) > Visible || list.Any(c => c.Center.DistanceTo2D(point) < c.Radius)) continue;
                float spark = (float)Math.Sin(Game.GameTime / 90.0) * 1.2f + (float)Math.Sin(Game.GameTime / 37.0) * 0.8f;
                Light(point, 1.2f, 255, 140, 50, 18f, 2.5f + spark * 0.3f);
                Light(point + new Vector3(7f, 0f, 0f), 4.5f, 255, 225, 180, 22f, 2f);
                Light(point + new Vector3(-7f, 0f, 0f), 4.5f, 255, 225, 180, 22f, 2f);
                drawn += 3;
            }
            foreach (var camp in list)
            {
                // Las fortalezas tienen sus propias luces (TownLights).
                if (camp.Radius >= Config.StrongholdSettings.Radius) continue;
                if (camp.Center.DistanceTo2D(player.Position) > Visible + camp.Radius) continue;
                float flicker = (float)Math.Sin(Game.GameTime / 90.0) * 0.6f + (float)Math.Sin(Game.GameTime / 37.0) * 0.4f;
                Light(camp.Center, 1.2f, 255, 140, 50, 16f, 2.5f + flicker * 0.5f);
                // Cuatro focos repartidos, más altos y más blancos.
                for (int i = 0; i < 4; i++)
                {
                    double angle = i * Math.PI / 2 + Math.PI / 4;
                    var at = camp.Center + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * (camp.Radius * 0.6f);
                    Light(at, 4.5f, 255, 225, 180, camp.Radius * 0.9f, 2f);
                }
                foreach (var (from, to) in camp.Gates) Light((from + to) * 0.5f, 4f, 255, 245, 220, 16f, 2f);
                drawn += 5 + camp.Gates.Count();
            }
            return drawn;
        }

        private static void Light(Vector3 at, float height, int r, int g, int b, float range, float intensity) =>
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, at.X, at.Y, at.Z + height, r, g, b, range, intensity);
    }
}
