namespace UltimoRefugio.Items
{
    /// <summary>Nombre de cada categoría para la interfaz.</summary>
    internal static class CategoryNames
    {
        public static string Of(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Weapon: return "Arma";
                case ItemCategory.Ammo: return "Munición";
                case ItemCategory.Attachment: return "Accesorio";
                case ItemCategory.Clothing: return "Ropa";
                case ItemCategory.Backpack: return "Mochila";
                case ItemCategory.Medicine: return "Medicina";
                case ItemCategory.Food: return "Comida";
                case ItemCategory.Drink: return "Bebida";
                case ItemCategory.Fuel: return "Combustible";
                case ItemCategory.Tool: return "Herramienta";
                case ItemCategory.Building: return "Construcción";
                case ItemCategory.Scrap: return "Material";
                case ItemCategory.Mechanical: return "Pieza mecánica";
                case ItemCategory.Electronic: return "Componente";
                case ItemCategory.Gear: return "Equipamiento";
                default: return "Especial";
            }
        }
    }
}
