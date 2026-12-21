namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>Nombre legible de una prenda: tipo real (según el nombre del catálogo) + color.</summary>
    internal static class GarmentNames
    {
        /// <summary>Del personaje que lleva el jugador ahora.</summary>
        public static string Of(bool prop, int slot, bool custom, int drawable, int texture) =>
            GarmentIdentity.Name(GarmentIdentity.CurrentIsFemale, prop, slot, custom, drawable, texture);

        public static string Of(Garment g) =>
            GarmentIdentity.Name(GarmentIdentity.IsFemale(g.Model), g.Prop, g.Slot, Character.Wardrobe.IsCustom, g.Drawable, g.Texture);

        /// <summary>Nombre de la prenda guardada en un montón «garment» (formato de Garment.Serialize con '_').</summary>
        public static string OfStack(string attachments)
        {
            var g = Garment.Parse((attachments ?? "").Replace('_', ':'));
            return g == null ? "Prenda" : Of(g);
        }
    }
}
