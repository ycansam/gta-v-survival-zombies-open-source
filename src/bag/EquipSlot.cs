namespace UltimoRefugio.Bag
{
    /// <summary>Un hueco del maniquí: qué es, dónde va y qué lleva puesto o en la mano.</summary>
    internal sealed class EquipSlot
    {
        /// <summary>Columna 0 = izquierda, 1 = derecha, 2 = fila de armas (columnas 0-5 en <see cref="Row"/> 6).</summary>
        public int Col, Row;
        public string Label, Icon;
        /// <summary>Nombre corto de la ranura, escrito bajo las casillas de armas.</summary>
        public string Caption;
        /// <summary>Objeto con acciones (arma, mochila); nulo si es solo ropa.</summary>
        public BagItem? Item;
        /// <summary>Descripción de la prenda puesta; nula si va vacío.</summary>
        public string Worn;

        /// <summary>Protección (%) de la prenda puesta.</summary>
        public int Protection;

        /// <summary>Hueco de ropa: si es accesorio de ped (prop) o componente, y su número en el ped; -1 si no es ropa.</summary>
        public bool Prop;
        public int PedSlot = -1;

        public bool IsGarment => PedSlot >= 0;

        public bool Filled => Worn != null || Item != null;
    }
}
