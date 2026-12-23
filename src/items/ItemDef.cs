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
            float weight, int maxStack, int value, bool restricted = false, LootGroup? group = null, uint weapon = 0)
        {
            Id = id;
            Name = name;
            Category = category;
            Rarity = rarity;
            Weight = weight;
            MaxStack = maxStack;
            Value = value;
            Restricted = restricted;
            Weapon = weapon;
            Group = group ?? (LootGroup)System.Enum.Parse(typeof(LootGroup), category.ToString());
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
        /// <summary>Solo sale si un pool de botín lo nombra.</summary>
        public bool Restricted { get; }
        /// <summary>Hash del arma; 0 si el objeto no es un arma.</summary>
        public uint Weapon { get; }
        public bool IsWeapon => Weapon != 0;
        public LootGroup Group { get; }
    }
}
