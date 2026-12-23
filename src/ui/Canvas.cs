using System;
using System.Collections.Generic;
using System.Globalization;

namespace UltimoRefugio.Ui
{
    /// <summary>
    /// Del lienzo de diseño (1280×720) a la pantalla: escala de interfaz y de texto (interfaz.ini) y, en pantallas más
    /// anchas que 16:9, compresión horizontal hacia el centro para que nada se estire. Sin dependencias del juego.
    /// </summary>
    internal sealed class Canvas
    {
        public const float MinScale = 0.8f, MaxScale = 1f, MinText = 0.85f, MaxText = 1.2f;
        private const float Wide = 16f / 9f;

        public float Scale { get; private set; } = 1f;
        public float TextScale { get; private set; } = 1f;

        /// <summary>Compresión horizontal por la relación de aspecto (1 en 16:9 o más estrecho).</summary>
        public float Squeeze { get; private set; } = 1f;

        public void SetAspect(float aspect) => Squeeze = aspect > Wide + 0.01f ? Wide / aspect : 1f;

        public float X(float x) => 640f + (x - 640f) * Scale * Squeeze;
        public float Y(float y) => 360f + (y - 360f) * Scale;
        public float W(float w) => w * Scale * Squeeze;
        public float H(float h) => h * Scale;
        public float Font(float scale) => scale * Scale * TextScale;

        /// <summary>De pantalla (en unidades de 1280×720) al lienzo de diseño.</summary>
        public float DesignX(float screenX) => 640f + (screenX - 640f) / (Scale * Squeeze);
        public float DesignY(float screenY) => 360f + (screenY - 360f) / Scale;

        /// <summary>Lee «escala_interfaz=» y «escala_texto=»; lo que no valga se ignora y lo demás se acota.</summary>
        public void Read(IEnumerable<string> lines)
        {
            Scale = TextScale = 1f;
            foreach (var line in lines)
            {
                var parts = line.Split('=');
                if (parts.Length != 2 || !float.TryParse(parts[1].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float value)) continue;
                switch (parts[0].Trim().ToLowerInvariant())
                {
                    case "escala_interfaz": Scale = Math.Max(MinScale, Math.Min(MaxScale, value)); break;
                    case "escala_texto": TextScale = Math.Max(MinText, Math.Min(MaxText, value)); break;
                }
            }
        }
    }
}
