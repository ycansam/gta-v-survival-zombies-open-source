namespace UltimoRefugio.Bag
{
    /// <summary>Cómo sale el haz en primera persona: dónde va montada, su tono y su potencia.</summary>
    internal struct BeamStyle
    {
        public int Mount, Red, Green, Blue;
        public float Power, Smoothing;

        public static BeamStyle Of(int mount, int tone, float power, float smoothing)
        {
            var (red, green, blue) = tone == 0 ? (200, 220, 255) : tone == 2 ? (255, 214, 170) : (235, 240, 255);
            return new BeamStyle { Mount = mount, Red = red, Green = green, Blue = blue, Power = power, Smoothing = smoothing };
        }
    }
}
