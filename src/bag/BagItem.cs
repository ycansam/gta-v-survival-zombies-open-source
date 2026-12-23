namespace UltimoRefugio.Bag
{
    internal enum BagKind { Weapon, Stack, Clothing, Pack, Accessory }

    /// <summary>Un hueco ocupado de la mochila.</summary>
    internal struct BagItem
    {
        public BagKind Kind;
        public string Label;
        /// <summary>Arma, hueco de la rejilla o posición en el ropero.</summary>
        public int Key;
        /// <summary>Para dibujarlo: categoría, rareza, cantidad, peso por unidad y una línea de detalle.</summary>
        public UltimoRefugio.Items.ItemCategory Category;
        public UltimoRefugio.Items.Rarity Rarity;
        public int Count;
        /// <summary>Balas que lleva un arma puesta.</summary>
        public int Rounds;
        public float UnitWeight;
        public string Detail;
        /// <summary>Nombre del PNG del icono (sin extensión); si falta el fichero se dibuja el pictograma.</summary>
        public string Icon;
        /// <summary>Etiqueta corta de estado («Pasado», «Caducado», «rota»…); nulo si está bien o no lleva.</summary>
        public string State;

        /// <summary>El nombre solo, sin cantidad ni rareza.</summary>
        public string Name => (Label ?? "").Split(new[] { "  " }, System.StringSplitOptions.None)[0];
    }
}
