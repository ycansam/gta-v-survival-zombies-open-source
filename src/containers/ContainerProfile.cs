using UltimoRefugio.Items;
using static UltimoRefugio.Items.LootGroup;

namespace UltimoRefugio.Containers
{
    /// <summary>Qué guarda cada mueble: huecos, peso, tiradas, probabilidad de estar vacío y peso de cada grupo (datos puros).</summary>
    internal sealed class ContainerProfile
    {
        public string Name;
        /// <summary>Tabla propia del mueble; nula si da lo de la habitación.</summary>
        public LootPlace? Place;
        public int Slots, MaxRolls;
        public float Kg, Empty, QualityBonus;
        /// <summary>Peso de los grupos no nombrados.</summary>
        public float Rest;
        public (LootGroup Group, float Factor)[] Groups = new (LootGroup, float)[0];

        public float Factor(LootGroup group)
        {
            foreach (var row in Groups)
                if (row.Group == group) return row.Factor;
            return Rest;
        }

        public static ContainerProfile Of(ContainerKind kind)
        {
            switch (kind)
            {
                case ContainerKind.Safe:
                    var safe = P("Caja fuerte", 8, 15f, 3, 0.25f, 0f, new (LootGroup, float)[0], 1f);
                    safe.Place = LootPlace.Strongbox;
                    return safe;
                case ContainerKind.Fridge: return P("Nevera", 8, 15f, 4, 0.35f, 0f, new[] { (Food, 5f), (Drink, 5f), (Medicine, 0.3f) });
                case ContainerKind.Freezer: return P("Congelador", 8, 15f, 1, 0.85f, 0f, new[] { (Food, 1f) });
                case ContainerKind.MedicineCabinet: return P("Botiquín", 6, 6f, 3, 0.35f, 0f, new[] { (Medicine, 1f) });
                case ContainerKind.Wardrobe: return P("Armario", 10, 25f, 3, 0.3f, 0f,
                    new[] { (Clothing, 8f), (LootGroup.Backpack, 4f), (Gear, 1f), (Melee, 0.5f), (CommonGun, 0.5f) });
                case ContainerKind.Locker: return P("Taquilla", 8, 20f, 3, 0.35f, 0f,
                    new[] { (Clothing, 3f), (LootGroup.Backpack, 2f), (Gear, 2f), (Medicine, 1f), (Ammo, 1f), (Drink, 0.5f), (CommonGun, 0.5f) });
                case ContainerKind.Drawers: return P("Cajones", 6, 8f, 3, 0.35f, 0f,
                    new[] { (Gear, 3f), (Electronic, 2f), (Clothing, 2f), (Medicine, 1f), (Ammo, 1f), (Special, 3f), (Scrap, 1f), (Melee, 0.5f), (Drink, 1.5f) });
                case ContainerKind.Desk: return P("Escritorio", 6, 8f, 2, 0.4f, 0f,
                    new[] { (Electronic, 4f), (Gear, 2f), (Special, 3f), (Scrap, 1f), (Drink, 0.5f), (CommonGun, 0.3f) });
                case ContainerKind.Luggage: return P("Equipaje", 6, 12f, 3, 0.25f, 0f,
                    new[] { (Clothing, 3f), (Gear, 2f), (Medicine, 1f), (LootGroup.Backpack, 1f), (Ammo, 1f), (Special, 2f), (CommonGun, 0.5f), (Drink, 2f) });
                case ContainerKind.Bin: return P("Papelera", 4, 6f, 2, 0.6f, -0.3f, new[] { (Scrap, 5f), (Food, 0.5f), (Drink, 0.5f) }, 0.1f);
                case ContainerKind.Box: return P("Caja", 8, 30f, 3, 0.35f, 0f, new[] { (Tool, 2f), (Scrap, 2f), (Building, 2f), (Clothing, 0.5f) }, 1f);
                case ContainerKind.Table: return P("Mesa", 4, 8f, 2, 0.55f, 0f, new[] { (Food, 1f), (Drink, 1f), (Gear, 1f) }, 0.4f);
                case ContainerKind.Cabinet: return P("Mueble", 8, 15f, 3, 0.35f, 0f, new (LootGroup, float)[0], 1f);
                default: return P("Estantería", 8, 20f, 3, 0.35f, 0f, new[] { (Clothing, 0.5f) }, 1f);
            }
        }

        private static ContainerProfile P(string name, int slots, float kg, int rolls, float empty, float quality,
            (LootGroup, float)[] groups, float rest = 0f) => new ContainerProfile
            { Name = name, Slots = slots, Kg = kg, MaxRolls = rolls, Empty = empty, QualityBonus = quality, Groups = groups, Rest = rest };
    }
}
