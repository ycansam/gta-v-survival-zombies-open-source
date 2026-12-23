namespace UltimoRefugio.Config
{
    /// <summary>Ayuda tras morir varias veces en el mismo sitio: menos infectados en esa zona.</summary>
    internal static class ReliefSettings
    {
        /// <summary>Muertes a menos de esto (m) cuentan como la misma zona, que es también la que se alivia.</summary>
        public const float Radius = 150f;
        /// <summary>Factor sobre los infectados con 2 muertes en la zona, y con 3 o más (tope).</summary>
        public const float SecondDeath = 0.65f, ThirdDeath = 0.40f;
        /// <summary>Sin morir durante este rato, se olvida todo.</summary>
        public const int ForgetMinutes = 18;
        /// <summary>Tras volver a la zona, alejarse esto (m) la olvida.</summary>
        public const float LeaveDistance = 450f;
    }
}
