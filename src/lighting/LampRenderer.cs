using System.Collections.Generic;
using GTA;
using GTA.Native;
using UltimoRefugio.Config;

namespace UltimoRefugio.Lighting
{
    /// <summary>Dibuja cada fotograma solo las lámparas elegidas (las luces duran un fotograma).</summary>
    internal static class LampRenderer
    {
        public static int Draw(List<AmbientLamp> chosen, float factorOutdoor, float factorIndoor)
        {
            int now = Game.GameTime, drawn = 0;
            foreach (var l in chosen)
            {
                float level = LampFlicker.Level(l, now) * (l.Interior != 0 ? factorIndoor : factorOutdoor);
                if (level <= 0.02f) continue;
                var p = l.Profile;
                Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, l.Position.X, l.Position.Y, l.Position.Z + p.Height, p.R, p.G, p.B, p.Range, p.Intensity * level);
                drawn++;
            }
            return drawn;
        }
    }
}
