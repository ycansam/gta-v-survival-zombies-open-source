using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Items;

namespace UltimoRefugio.Resources
{
    /// <summary>
    /// Existencias del jugador sobre huecos reales. Las propiedades de siempre (comida, agua…)
    /// cuentan objetos del catálogo, así que el resto del mod sigue funcionando igual.
    /// </summary>
    internal sealed class Inventory
    {
        public const int BaseSlots = 12;
        public const float BaseWeight = 20f;

        private const string FoodId = "food_can", WaterId = "water_bottle", MedicineId = "bandage",
            MaterialsId = "scrap", FuelId = "fuel_can";

        public Inventory()
        {
            Slots = new SlotInventory(BaseSlots, BaseWeight);
            Food = 3;
            Water = 3;
            Medicine = 2;
            Fuel = 1;
        }

        public SlotInventory Slots { get; private set; }

        public int Food { get => Slots.Count(FoodId); set => Set(FoodId, value); }
        public int Water { get => Slots.Count(WaterId); set => Set(WaterId, value); }
        public int Medicine { get => Slots.Count(MedicineId); set => Set(MedicineId, value); }
        public int Materials { get => Slots.Count(MaterialsId); set => Set(MaterialsId, value); }
        public int Fuel { get => Slots.Count(FuelId); set => Set(FuelId, value); }

        /// <summary>La mejor bebida que no esté caducada; nulo si no queda.</summary>
        public ItemStack TakeWater() => Slots.TakeBest(WaterId, ItemCondition.Stale);
        public bool TakeFuel() => Take(FuelId, 1);
        public ItemStack TakeFood() => Slots.TakeBest(FoodId, ItemCondition.Stale);
        public bool TakeMedicine() => Take(MedicineId, 1);
        /// <summary>Gasta valor de trueque (chatarra primero, luego lo más barato y común).</summary>
        public bool TakeMaterials(int amount) => Pay(amount);

        /// <summary>Valor de trueque de todo lo que se puede entregar como pago.</summary>
        public int Wealth => Payable().Sum(s => ItemCondition.Value(s) * s.Count);

        /// <summary>Paga con los objetos de menos valor y menos rareza hasta cubrir el precio; sin cambio.</summary>
        public bool Pay(int value)
        {
            if (value <= 0) return true;
            if (Wealth < value) return false;
            int paid = 0;
            foreach (var slot in Enumerable.Range(0, Slots.Size)
                .Where(i => Slots[i] != null && IsPayable(Slots[i]))
                .OrderBy(i => Slots[i].Def.Id == MaterialsId ? 0 : 1)
                .ThenBy(i => ItemCondition.Value(Slots[i])).ThenBy(i => (int)Slots[i].Def.Rarity).ToList())
            {
                while (paid < value && Slots[slot] != null)
                {
                    paid += ItemCondition.Value(Slots[slot]);
                    Slots.Take(slot, 1);
                }
                if (paid >= value) break;
            }
            return true;
        }

        private IEnumerable<ItemStack> Payable() =>
            Enumerable.Range(0, Slots.Size).Select(i => Slots[i]).Where(s => s != null && IsPayable(s));

        // Lo que no se entrega: equipo de uno mismo y objetos especiales.
        private static bool IsPayable(ItemStack s) => s.Def.Category != ItemCategory.Backpack
            && s.Def.Category != ItemCategory.Special && s.Def.Category != ItemCategory.Attachment
            && s.Def.Category != ItemCategory.Clothing && s.Def.Category != ItemCategory.Weapon;


        /// <summary>Cambia la capacidad (mochila equipada) sin perder lo que ya se lleva.</summary>
        public void Resize(int slots, float maxWeight)
        {
            var bigger = new SlotInventory(Math.Max(slots, 1), maxWeight);
            for (int i = 0; i < Slots.Size; i++)
                if (Slots[i] != null) bigger.TryAdd(Slots[i]);
            Slots = bigger;
        }

        public override string ToString() =>
            $"Comida {Food}   Medicinas {Medicine}   Materiales {Materials}   Agua {Water}   Garrafas {Fuel}";

        private bool Take(string id, int amount)
        {
            if (amount <= 0) return true;
            if (Slots.Count(id) < amount) return false;
            for (int i = 0; i < Slots.Size && amount > 0; i++)
                if (Slots[i] != null && Slots[i].Def.Id == id) amount -= Slots.Take(i, amount).Count;
            return true;
        }

        private void Set(string id, int value)
        {
            int current = Slots.Count(id);
            value = Math.Max(0, value);
            if (value < current) { Take(id, current - value); return; }
            var def = ItemCatalog.Get(id);
            // Lo que no cabe por peso o huecos se queda fuera: la mochila es limitada.
            for (int i = current; i < value; i++)
                if (!Slots.TryAdd(new ItemStack(def, 1))) break;
        }
    }
}
