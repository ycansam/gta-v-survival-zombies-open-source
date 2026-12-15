using System.Collections.Generic;

namespace NightPatch
{
    /// <summary>Cuánto se deja de cada luz por la noche y de lejos. Cambiar aquí para aclarar u oscurecer.</summary>
    internal static class NightValues
    {
        /// <summary>
        /// Peso del cambio en cada una de las 13 horas clave del clima
        /// (00, 05, 06, 07, 10, 12, 16, 17, 18, 19, 20, 21 y 22 h).
        /// </summary>
        public static readonly float[] Weight = { 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0.5f, 1f, 1f };

        /// <summary>Variables del clima que se multiplican.</summary>
        public static readonly Dictionary<string, float> Scale = new Dictionary<string, float>
        {
            // El resplandor anaranjado de la ciudad.
            { "light_artificial_ext_down_intensity", 0f },
            { "light_artificial_ext_up_intensity", 0f },
            // Cielo, luna y ambiente.
            { "light_natural_amb_down_intensity", 0.08f },
            { "light_natural_amb_up_intensity", 0.08f },
            { "natural_ambient_multiplier", 0.15f },
            { "light_directional_amb_intensity", 0.08f },
            { "light_dir_mult", 0.2f },
            { "reflection_tweak_exterior_amb", 0.1f },
            { "sky_hdr", 0.12f },
            { "sky_moon_iten", 0.3f },
            { "fog_hdr", 0.08f },
            { "fog_haze_hdr", 0.08f },
            { "postfx_intensity_bloom", 0.5f },
            // Luces de edificios y farolas a lo lejos.
            { "lodlight_range_mult", 0f },
            { "sprite_brightness", 0.3f },
            { "water_reflection_distant_light_intensity", 0f },
        };

        /// <summary>Variables que se fijan: sin tope bajo, la imagen se aclara sola en la oscuridad.</summary>
        public static readonly Dictionary<string, float> Set = new Dictionary<string, float>
        {
            { "postfx_exposure_max", 0f },
        };

        /// <summary>Ajustes generales (visualsettings.dat).</summary>
        public static readonly Dictionary<string, string> Visual = new Dictionary<string, string>
        {
            { "distantlights.size", "0.0" },
            { "distantlights.sizeReflections", "0.0" },
            { "distantlights.sizeMin", "0.0" },
            { "lodlight.small.range", "0.0" },
            { "lodlight.medium.range", "0.0" },
            { "lodlight.large.range", "0.0" },
            { "lodlight.large.corona.range", "0.0" },
        };
    }
}
