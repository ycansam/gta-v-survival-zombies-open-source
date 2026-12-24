using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Bag.Clothing;
using UltimoRefugio.Config;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;

namespace LootSim
{
    /// <summary>Estado de conservación, rarezas y que copiar o guardar un montón no lo pierda.</summary>
    internal static class ConditionChecks
    {
        public static void Run(IList<string> failures)
        {
            void Check(bool ok, string what) { if (!ok) failures.Add("estado: " + what); }

            var food = ItemCatalog.Get("food_can");
            Check(ItemSerializer.Read("food_can:2:0:").Condition == 100, "guardado antiguo sin estado");
            foreach (int c in new[] { ItemCondition.Stale, ItemCondition.Spoiled })
                Check(ItemSerializer.Read(ItemSerializer.Write(new ItemStack(food, 2) { Condition = c })).Condition == c, "ida y vuelta " + c);

            Check(!new ItemStack(food) { Condition = 25 }.CanMerge(new ItemStack(food)), "estados distintos no se juntan");
            Check(new ItemStack(food) { Condition = 50 }.CanMerge(new ItemStack(food) { Condition = 50 }), "estados iguales se juntan");

            var bag = new SlotInventory(4, 100f);
            bag.TryAdd(new ItemStack(food) { Condition = 25 });
            Check(bag.TakeBest("food_can", ItemCondition.Stale) == null, "lo caducado no se consume solo");
            bag.TryAdd(new ItemStack(food) { Condition = 50 });
            bag.TryAdd(new ItemStack(food));
            Check(bag.TakeBest("food_can", ItemCondition.Stale)?.Condition == 100, "se toma la mejor");
            Check(bag.Count("food_can") == 2, "tomar una no duplica ni pierde");

            var copy = new ItemStack(food) { Charge = 3, Attachments = "1", Condition = 50 }.With(4);
            Check(copy.Count == 4 && copy.Charge == 3 && copy.Attachments == "1" && copy.Condition == 50, "With conserva todo");

            Check(ItemCondition.Roll(0.99, 0f) == 25 && ItemCondition.Roll(0.99, 1f) == 50, "tirada de estado");
            var rarities = (Rarity[])Enum.GetValues(typeof(Rarity));
            Check(rarities.Zip(rarities.Skip(1), (a, b) => RarityInfo.Weight(a) > RarityInfo.Weight(b)).All(x => x), "pesos decrecientes");
            foreach (LootPlace place in Enum.GetValues(typeof(LootPlace)))
            {
                float rare = RarityProfile.Factor(place, Rarity.Rare), epic = RarityProfile.Factor(place, Rarity.Epic),
                    middle = RarityProfile.Factor(place, Rarity.VeryRare);
                Check(middle >= Math.Min(rare, epic) && middle <= Math.Max(rare, epic), "factor muy raro en " + place);
            }
            Check(Consumption.Of(100) == (1f, 0) && Consumption.Of(50) == (0.6f, 0) && Consumption.Of(25) == (0.35f, 12), "consumo");

            // Armas y ropa no se desgastan: lo guardado con estado bajo carga como nuevo.
            var gun = ItemCatalog.Get("wpn_pistol");
            var worn = ItemSerializer.Read("wpn_pistol:1:9::25");
            Check(worn.Condition == 100 && worn.Charge == 9, "arma guardada desgastada carga como nueva");
            Check(ItemCondition.Name(worn) == null && ItemCondition.Value(worn) == gun.Value, "arma sin estado y a su valor");
            var roller = new LootRoller(() => 0.99);
            Check(roller.RollGroup(LootPlace.Police, LootGroup.CommonGun, 0f).Condition == 100, "arma encontrada nueva");
            var garment = ItemSerializer.Read("garment:1:0:x:25");
            Check(garment.Condition == 100 && ItemCondition.Name(garment) == null, "prenda guardada gastada carga como nueva");

            GarmentStains.Stain("a");
            GarmentStains.Load(GarmentStains.SaveLine.Split('=')[1].Split(','));
            Check(GarmentStains.Bloody("a"), "sangre tras cargar");
            GarmentStains.Clear();

            foreach (SearchKind kind in Enum.GetValues(typeof(SearchKind)))
            {
                Check(SearchSettings.Ms(kind) == 0, "búsqueda " + kind);
            }
        }
    }
}
