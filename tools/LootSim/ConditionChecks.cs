using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Bag.Clothing;
using UltimoRefugio.Config;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;
using UltimoRefugio.Weapons;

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

            var gun = ItemCatalog.Get("wpn_pistol");
            Check(ItemSerializer.Read(ItemSerializer.Write(new ItemStack(gun) { Charge = 9, Condition = 25 })).Condition == 25, "arma ida y vuelta");
            Check(JamRule.Chance(100) == 0 && JamRule.Chance(50) > 0 && JamRule.Chance(25) > JamRule.Chance(50), "atasco por estado");
            WeaponWear.Set(1u, 50f);
            WeaponWear.Add(1u, JamRule.KitRestore);
            Check(WeaponWear.Get(1u) == 95 && WeaponWear.Get(2u) == 100, "limpieza de arma");
            WeaponWear.Clear();

            GarmentWear.Found("a", 50);
            GarmentWear.Found("a", 100);
            Check(GarmentWear.Get("a") == 50 && GarmentWear.Protect(20, "a") == 14 && GarmentWear.Protect(20, "b") == 20, "ropa gastada");
            string line = GarmentWear.SaveLine.Split('=')[1];
            GarmentWear.Load(line.Split(','));
            Check(GarmentWear.Get("a") == 50, "ropa tras cargar");
            GarmentWear.Clear();

            foreach (SearchKind kind in Enum.GetValues(typeof(SearchKind)))
            {
                var (ms, noise) = SearchSettings.Of(kind);
                Check(ms > 0 && (noise >= 22f) == (kind == SearchKind.Safe), "búsqueda " + kind);
            }
        }
    }
}
