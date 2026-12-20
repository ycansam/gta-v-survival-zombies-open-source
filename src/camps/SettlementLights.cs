using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Convoys;

namespace UltimoRefugio.Camps
{
    /// <summary>
    /// De noche, cada asentamiento del mapa (base, campamento, refugio, refugiados, control, fortaleza) se ve iluminado,
    /// con o sin recinto construido: se apoya en los cortes guardados, que existen siempre. Sin tope de luces.
    /// </summary>
    internal static class SettlementLights
    {
        private const float Visible = 320f;
        private const int Dusk = 19, Dawn = 7;
        private static readonly Dictionary<string, float> Ground = new Dictionary<string, float>();
        private static int _nextGround;

        /// <summary>Cada fotograma: las luces solo duran uno. Devuelve cuántas dibuja.</summary>
        public static int Draw(Ped player, IEnumerable<Cut> sites)
        {
            int hour = World.CurrentTimeOfDay.Hours;
            if (hour < Dusk && hour >= Dawn) return 0;
            bool refresh = Game.GameTime >= _nextGround;
            if (refresh) _nextGround = Game.GameTime + 2000;
            int drawn = 0;
            foreach (var site in sites)
            {
                float dx = site.x - player.Position.X, dy = site.y - player.Position.Y;
                float far = (float)Math.Sqrt(dx * dx + dy * dy);
                if (far > Visible + site.r) continue;
                float z = player.Position.Z;
                if (far > 80f)
                {
                    if (refresh || !Ground.ContainsKey(site.id))
                    {
                        float h = World.GetGroundHeight(new Vector2(site.x, site.y));
                        if (h > -50f && h != 0f) Ground[site.id] = h;
                    }
                    if (Ground.TryGetValue(site.id, out float known)) z = known;
                }
                var center = new Vector3(site.x, site.y, z);
                float spark = (float)Math.Sin(Game.GameTime / 90.0) * 2f + (float)Math.Sin(Game.GameTime / 37.0) * 1.2f;
                Light(center, 1.3f, 255, 140, 50, 24f, 4f + spark * 0.3f);
                Light(center, 7f, 255, 225, 180, site.r + 20f, 2f);
                int ring = 6;
                for (int i = 0; i < ring; i++)
                {
                    double angle = i * 2 * Math.PI / ring + 0.4;
                    var at = center + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * (site.r * 0.7f);
                    Light(at, 5f, 255, 225, 180, 34f, 3.5f);
                }
                drawn += 2 + ring;
            }
            return drawn;
        }

        private static void Light(Vector3 at, float height, int r, int g, int b, float range, float intensity) =>
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, at.X, at.Y, at.Z + height, r, g, b, range, intensity);
    }
}
