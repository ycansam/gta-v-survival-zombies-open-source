namespace UltimoRefugio.Bag
{
    internal enum BagKind { Weapon, Food, Water, Medicine, Materials, Fuel, Clothing }

    /// <summary>Un hueco ocupado de la mochila.</summary>
    internal struct BagItem
    {
        public BagKind Kind;
        public string Label;
        /// <summary>Arma, o posición en el ropero.</summary>
        public int Key;
    }
}
