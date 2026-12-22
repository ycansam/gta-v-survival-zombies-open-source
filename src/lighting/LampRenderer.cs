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
                bool far = l.Interior == 0 && l.Distance2 > LightingSettings.FarFrom * LightingSettings.FarFrom;
                float level = (far ? LampFlicker.Far(l, now) : LampFlicker.Level(l, now)) * (l.Interior != 0 ? factorIndoor : factorOutdoor);
                if (level <= 0.02f) continue;
                var p = l.Profile;
                float range = p.Range, intensity = p.Intensity;
                if (far)
                {
                    range *= System.Math.Min(LightingSettings.FarRangeMax, 1f + (float)System.Math.Sqrt(l.Distance2) / LightingSettings.FarRangeDiv);
                    intensity *= LightingSettings.FarIntensity;
                }
                Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, l.Position.X, l.Position.Y, l.Position.Z + p.Height, p.R, p.G, p.B, range, intensity * level);
                drawn++;
            }
            return drawn;
        }
    }
}
