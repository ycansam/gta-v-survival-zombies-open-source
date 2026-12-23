namespace UltimoRefugio.Resources
{
    /// <summary>Cuánto está empapado el jugador (0-3): sube bajo la lluvia y baja a cubierto.</summary>
    internal static class Wetness
    {
        public const int Max = 3, Soaked = 2;

        public static int Next(int wet, bool exposed) => exposed ? (wet < Max ? wet + 1 : Max) : (wet > 0 ? wet - 1 : 0);

        /// <summary>La ropa empapada abriga una parte menos.</summary>
        public static int Warmth(int covered, int wet) => wet >= Soaked && covered > 0 ? covered - 1 : covered;
    }
}
