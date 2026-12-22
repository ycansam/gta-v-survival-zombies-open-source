using System;
using UltimoRefugio.Config;

namespace UltimoRefugio.Lighting
{
    /// <summary>Nivel de luz (0 a 1) de una lámpara en un instante: estable con oscilación, avería con ráfagas y apagones, o muerta.</summary>
    internal static class LampFlicker
    {
        public static float Level(AmbientLamp lamp, int now)
        {
            switch (lamp.State)
            {
                case LampState.Dead: return 0f;
                case LampState.Good: return Good(lamp, now);
                default: return Faulty(lamp, now);
            }
        }

        /// <summary>Lámpara lejana: sin parpadeo fino, solo encendida o apagada (las averiadas alternan por ventanas).</summary>
        public static float Far(AmbientLamp lamp, int now)
        {
            switch (lamp.State)
            {
                case LampState.Dead: return 0f;
                case LampState.Good: return 1f;
                default:
                    int window = (now + lamp.Phase) / lamp.WindowMs;
                    return LampHash.Mix(lamp.Id, 1000 + window) % 100 < LightingSettings.OutagePercent + LightingSettings.BurstPercent / 2 ? 0f : 1f;
            }
        }

        private static float Good(AmbientLamp l, int now)
        {
            float level = 1f + LightingSettings.Wobble * (float)Math.Sin((now + l.Phase) / 700.0);
            int t = now + l.Phase;
            if (t % 4000 < 220 && LampHash.Mix(l.Id, t / 4000) % 100 < LightingSettings.SagPercent) level *= LightingSettings.SagLevel;
            return level;
        }

        private static float Faulty(AmbientLamp l, int now)
        {
            int t = now + l.Phase;
            int window = t / l.WindowMs;
            uint roll = LampHash.Mix(l.Id, 1000 + window) % 100;
            if (roll < LightingSettings.OutagePercent) return 0f;
            bool fluor = l.Profile != null && l.Profile.Fluorescent;
            if (roll < LightingSettings.OutagePercent + LightingSettings.BurstPercent)
            {
                int slotMs = fluor ? LightingSettings.FluorSlotMs : LightingSettings.SlotMs;
                uint s = LampHash.Mix(l.Id, 5000 + t / slotMs) % 100;
                if (s >= (fluor ? LightingSettings.FluorBurstOnPercent : LightingSettings.BurstOnPercent)) return 0f;
                return 0.45f + 0.55f * (s / 100f);
            }
            return 0.85f + 0.1f * (float)Math.Sin(t / 230.0);
        }
    }
}
