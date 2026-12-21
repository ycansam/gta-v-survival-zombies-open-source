namespace UltimoRefugio.Items
{
    internal enum ItemCategory
    {
        Weapon, Ammo, Attachment, Clothing, Backpack, Medicine, Food, Drink, Fuel,
        Tool, Building, Scrap, Mechanical, Electronic, Gear, Special,
    }

    /// <summary>Definición fija de un tipo de objeto. Los datos de cada ejemplar van en <see cref="ItemStack"/>.</summary>
    internal sealed class ItemDef
    {
        public ItemDef(string id, string name, ItemCategory category, Rarity rarity,
            float weight, int maxStack, int value)
        {
            Id = id;
            Name = name;
            Category = category;
            Rarity = rarity;
            Weight = weight;
            MaxStack = maxStack;
            Value = value;
        }

        /// <summary>Clave estable que se escribe en el guardado.</summary>
        public string Id { get; }
        public string Name { get; }
        public ItemCategory Category { get; }
        public Rarity Rarity { get; }
        /// <summary>Peso de una unidad, en kg.</summary>
        public float Weight { get; }
        public int MaxStack { get; }
        /// <summary>Valor de trueque en unidades de chatarra; fija el precio en los comerciantes.</summary>
        public int Value { get; }
    }
}
