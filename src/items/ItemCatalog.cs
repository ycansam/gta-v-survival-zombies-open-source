using System.Collections.Generic;
using System.Linq;
using static UltimoRefugio.Items.ItemCategory;
using static UltimoRefugio.Items.Rarity;

namespace UltimoRefugio.Items
{
    /// <summary>Todos los tipos de objeto del juego. Datos puros: añadir uno es añadir una línea.</summary>
    internal static class ItemCatalog
    {
        private static readonly ItemDef[] All =
        {
            // Comida y bebida
            new ItemDef("food_can", "Lata de comida", Food, Common, 0.4f, 8, 2),
            new ItemDef("snack", "Aperitivo", Food, Common, 0.1f, 12, 1),
            new ItemDef("food_bar", "Barrita energética", Food, Common, 0.1f, 12, 1),
            new ItemDef("food_meal", "Ración militar", Food, Uncommon, 0.5f, 6, 4),
            new ItemDef("water_bottle", "Botella de agua", Drink, Common, 0.5f, 8, 2),
            new ItemDef("soda", "Refresco", Drink, Common, 0.35f, 8, 1),
            // Medicina
            new ItemDef("bandage", "Venda", Medicine, Common, 0.05f, 10, 2),
            new ItemDef("painkillers", "Analgésicos", Medicine, Uncommon, 0.05f, 10, 4),
            new ItemDef("medkit", "Botiquín", Medicine, Rare, 0.8f, 3, 12),
            new ItemDef("antibiotics", "Antibióticos", Medicine, Epic, 0.1f, 5, 25),
            new ItemDef("antiseptic", "Antiséptico", Medicine, Uncommon, 0.1f, 6, 6),
            new ItemDef("saline", "Suero fisiológico", Medicine, Uncommon, 0.5f, 4, 7),
            new ItemDef("surgical_kit", "Kit quirúrgico", Medicine, Rare, 0.6f, 2, 16),
            // Combustible, herramientas y materiales
            new ItemDef("fuel_can", "Bidón de gasolina", Fuel, Uncommon, 4f, 1, 10),
            new ItemDef("tools", "Caja de herramientas", Tool, Common, 3f, 1, 8),
            new ItemDef("scrap", "Chatarra", Scrap, Common, 0.5f, 20, 1),
            new ItemDef("planks", "Tablones", Building, Common, 1.5f, 10, 2),
            new ItemDef("car_parts", "Piezas de coche", Mechanical, Common, 2f, 4, 6),
            new ItemDef("engine_part", "Pieza de motor", Mechanical, Uncommon, 5f, 1, 20),
            new ItemDef("circuits", "Componentes electrónicos", Electronic, Uncommon, 0.2f, 10, 5),
            new ItemDef("spark_plugs", "Bujías", Mechanical, Uncommon, 0.1f, 8, 4),
            new ItemDef("oil_filter", "Filtro de aceite", Mechanical, Uncommon, 0.4f, 4, 5),
            new ItemDef("engine_oil", "Aceite de motor", Mechanical, Common, 1f, 3, 4),
            new ItemDef("fan_belt", "Correa del motor", Mechanical, Rare, 0.3f, 3, 12),
            new ItemDef("car_battery", "Batería", Mechanical, Rare, 6f, 1, 18),
            new ItemDef("tyre", "Neumático", Mechanical, Uncommon, 7f, 1, 8),
            new ItemDef("batteries", "Pilas", Electronic, Common, 0.1f, 12, 3),
            new ItemDef("wires", "Cables", Electronic, Common, 0.2f, 10, 2),
            new ItemDef("duct_tape", "Cinta americana", Tool, Common, 0.15f, 5, 2),
            new ItemDef("bolts", "Tornillería", Scrap, Common, 0.05f, 30, 1),
            new ItemDef("metal_sheet", "Chapa", Scrap, Common, 1.2f, 6, 2),
            new ItemDef("radio", "Radio", Electronic, Rare, 1f, 1, 15),
            new ItemDef("flashlight", "Linterna", Gear, Common, 0.3f, 1, 4),
            new ItemDef("handcuffs", "Esposas", Gear, Uncommon, 0.3f, 2, 6),
            new ItemDef("lighter", "Mechero", Gear, Common, 0.05f, 5, 1),
            // Munición por calibre
            new ItemDef("ammo_pistol", "Munición de pistola", Ammo, Common, 0.01f, 120, 1),
            new ItemDef("ammo_smg", "Munición de subfusil", Ammo, Uncommon, 0.01f, 150, 1),
            new ItemDef("ammo_shotgun", "Cartuchos de escopeta", Ammo, Uncommon, 0.03f, 48, 2),
            new ItemDef("ammo_rifle", "Munición de fusil", Ammo, Rare, 0.02f, 120, 2),
            new ItemDef("ammo_sniper", "Munición de precisión", Ammo, Epic, 0.03f, 30, 4),
            // Accesorios
            new ItemDef("att_suppressor", "Silenciador", Attachment, Epic, 0.4f, 1, 40),
            new ItemDef("att_scope", "Visor", Attachment, Rare, 0.5f, 1, 25),
            new ItemDef("att_holo", "Mira holográfica", Attachment, Rare, 0.3f, 1, 22),
            new ItemDef("att_grip", "Empuñadura", Attachment, Uncommon, 0.3f, 1, 12),
            new ItemDef("att_light", "Linterna de arma", Attachment, Uncommon, 0.2f, 1, 10),
            new ItemDef("att_mag", "Cargador ampliado", Attachment, Rare, 0.3f, 1, 20),
            // Ropa y mochilas
            new ItemDef("garment", "Prenda", Clothing, Common, 0.6f, 1, 3),
            new ItemDef("cloth_jacket", "Chaqueta", Clothing, Common, 0.8f, 1, 3),
            new ItemDef("cloth_vest", "Chaleco táctico", Clothing, Epic, 3f, 1, 45),
            new ItemDef("bag_small", "Mochila pequeña", Backpack, Common, 0.5f, 1, 6),
            new ItemDef("bag_medium", "Mochila de senderismo", Backpack, Uncommon, 0.8f, 1, 14),
            new ItemDef("bag_large", "Mochila táctica", Backpack, Epic, 1.2f, 1, 40),
            // Especiales
            new ItemDef("keycard", "Tarjeta de acceso", Special, Legendary, 0.05f, 1, 80),
            new ItemDef("mil_case", "Maletín militar", Special, Legendary, 4f, 1, 120),
        };

        private static readonly Dictionary<string, ItemDef> ById = All.ToDictionary(d => d.Id);

        public static IReadOnlyList<ItemDef> Items => All;

        public static ItemDef Get(string id) => ById.TryGetValue(id, out var def) ? def : null;
    }
}
