namespace UltimoRefugio.Items
{
    /// <summary>
    /// El botín del mundo no caduca (<see cref="Forever"/>); lo que suelta el jugador o un suceso, sí.
    /// Lo que le queda a una cosa tirada en el suelo, en segundos de juego real. Cumplido el plazo no se borra
    /// delante de la cara: espera a que salga de pantalla, como mucho <see cref="Grace"/> segundos más.
    /// </summary>
    internal sealed class GroundLife
    {
        public const double Seconds = 600, Grace = 60;

        public GroundLife(double left = Seconds) => Left = double.IsPositiveInfinity(left)
            ? left : System.Math.Max(-Grace, System.Math.Min(left, Seconds));

        public static GroundLife Forever() => new GroundLife(double.PositiveInfinity);

        public bool Temporary => !double.IsPositiveInfinity(Left);

        public double Left { get; private set; }

        /// <summary>Descuenta el tiempo jugado; verdadero si ya hay que borrarlo.</summary>
        public bool Elapse(double played, bool onScreen)
        {
            Left -= played;
            return Left <= 0 && (!onScreen || Left <= -Grace);
        }
    }
}
