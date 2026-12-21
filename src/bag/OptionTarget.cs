namespace UltimoRefugio.Bag
{
    /// <summary>Lo que está elegido al abrir el desplegable: un objeto de la rejilla o un hueco del maniquí.</summary>
    internal sealed class OptionTarget
    {
        public BagItem? Item;
        /// <summary>Hueco del maniquí; nulo si es una casilla de la rejilla.</summary>
        public EquipSlot Equip;
        /// <summary>Hueco de la rejilla (-1 si es ropa guardada o accesorio montado).</summary>
        public int GridSlot = -1;

        public string Title => Equip != null ? Equip.Label : Item.HasValue ? Item.Value.Label.Split(new[] { "  [" }, System.StringSplitOptions.None)[0] : "";
    }
}
