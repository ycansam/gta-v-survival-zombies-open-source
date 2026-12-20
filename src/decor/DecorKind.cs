namespace UltimoRefugio.Decor
{
    internal enum DecorKind { Grass, Bush, Tree, Weed, Vine, Pile, Litter, Bag, Bin, Fence, Wreck, Block }

    /// <summary>Un objeto planificado: dónde va y cómo; el modelo se elige al crearlo (Pick sobre los verificados).</summary>
    internal struct DecorSpot
    {
        public DecorKind Kind;
        public float X, Y, Heading, Pitch, Roll;
        public int Pick;
        /// <summary>Altura de la carretera cercana, para buscar el suelo; NaN si no hay ninguna.</summary>
        public float RoadZ;
        public bool Collide;
        /// <summary>Permite el punto sobre la calzada (crecimiento en calles).</summary>
        public bool AllowRoad;
        /// <summary>Solo modelos bajos (hasta 1,5 m).</summary>
        public bool LowOnly;
        /// <summary>Lado máximo del modelo en metros (0 = sin límite).</summary>
        public float MaxSide;
        /// <summary>Alto mínimo del modelo en metros (0 = sin límite); si ninguno cumple, se ignora.</summary>
        public float MinHeight;
        /// <summary>Prefijo del nombre del modelo (vacío = cualquiera); si ninguno cumple, se ignora.</summary>
        public string Prefix;
        /// <summary>Hierba de pradera: modelos grandes y bajos, y cuenta de descartes.</summary>
        public bool Meadow;
        /// <summary>Solo se crea cuando el jugador está a menos de 120 m (aclara la pradera lejana).</summary>
        public bool Sparse;
    }
}
