namespace UltimoRefugio.Vehicles
{
    internal enum RefuelOffer { None, Pump, UseCan, FillCan, EmptyStation }

    /// <summary>Qué se ofrece con la tecla de actuar respecto al combustible. Sin tipos del juego.</summary>
    internal static class RefuelChoice
    {
        /// <summary>Por encima de esto el depósito se da por lleno.</summary>
        public const float Full = 99f;

        /// <param name="level">Depósito del vehículo al alcance; nulo si no hay.</param>
        /// <param name="stock">Litros del surtidor al alcance; nulo si no hay.</param>
        /// <param name="roomForCan">Cabe otro bidón en la mochila.</param>
        public static RefuelOffer Of(float? level, float? stock, int cans, bool roomForCan, float canBelow, float canAmount)
        {
            // Primero el vehículo; con él lleno se llena el bidón.
            if (level < Full && stock > 0f) return RefuelOffer.Pump;
            if (level < canBelow && cans > 0) return RefuelOffer.UseCan;
            if (stock >= canAmount && roomForCan) return RefuelOffer.FillCan;
            return level < Full && stock.HasValue ? RefuelOffer.EmptyStation : RefuelOffer.None;
        }
    }
}
