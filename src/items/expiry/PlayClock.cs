namespace UltimoRefugio.Items
{
    /// <summary>
    /// Tiempo real jugado entre consultas. La pausa y la carga no cuentan, y un salto largo (juego parado
    /// o minimizado) solo suma <see cref="MaxStep"/>.
    /// </summary>
    internal sealed class PlayClock
    {
        public const double MaxStep = 0.5;

        private double? _last;
        private double _pending;

        /// <summary>Se llama cada fotograma con un reloj real en segundos.</summary>
        public void Advance(double now, bool paused)
        {
            if (_last is double last && !paused) _pending += System.Math.Max(0, System.Math.Min(now - last, MaxStep));
            _last = now;
        }

        /// <summary>Lo acumulado desde la vez anterior.</summary>
        public double Take()
        {
            double played = _pending;
            _pending = 0;
            return played;
        }
    }
}
