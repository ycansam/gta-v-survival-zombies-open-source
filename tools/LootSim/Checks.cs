using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Items;

namespace LootSim
{
    /// <summary>Comprobaciones sobre las tablas y el catálogo; los fallos se acumulan en <see cref="Failures"/>.</summary>
    internal static class Checks
    {
        private const int Rolls = 200000;
        private const float Tolerance = 0.7f;

        private static readonly LootPlace[] Armed =
        {
            LootPlace.Military, LootPlace.Bunker, LootPlace.Soldier, LootPlace.CarMilitary, LootPlace.MilBarracks,
            LootPlace.MilArmory, LootPlace.MilDepot, LootPlace.MilOffice, LootPlace.Police, LootPlace.CarPolice,
            LootPlace.Government, LootPlace.Armory, LootPlace.Strongbox,
        };

        private static readonly (LootPlace Place, float Weight)[] Civil =
        {
            (LootPlace.Home, 20), (LootPlace.CarCivil, 14), (LootPlace.CarTrunk, 12), (LootPlace.Garage, 8),
            (LootPlace.Shop, 8), (LootPlace.Warehouse, 8), (LootPlace.Workshop, 6), (LootPlace.Other, 6),
            (LootPlace.Office, 5), (LootPlace.Supermarket, 5), (LootPlace.Truck, 4), (LootPlace.Station, 4),
        };

        public static readonly List<string> Failures = new List<string>();

        internal static void Expect(bool ok, string what)
        {
            if (!ok) Failures.Add(what);
        }

        public static float Share(LootPlace place, params LootGroup[] groups) =>
            LootProfile.For(place).Where(p => groups.Contains(p.Group)).Sum(p => p.Weight);

        public static void Tables()
        {
            foreach (LootPlace place in Enum.GetValues(typeof(LootPlace)))
            {
                try
                {
                    var table = LootProfile.For(place);
                    Expect(Math.Abs(table.Sum(p => p.Weight) - 100f) <= 0.01f, $"{place}: suma {table.Sum(p => p.Weight)}");
                    foreach (var row in table) Expect(LootPools.For(place, row.Group).Count > 0, $"{place}: pool vacío {row.Group}");
                }
                catch (Exception e) { Failures.Add($"{place}: {e.Message}"); }
            }
        }

        public static void Sampling()
        {
            foreach (LootPlace place in Enum.GetValues(typeof(LootPlace)))
            {
                var roller = new LootRoller(new Random(1234).NextDouble);
                var seen = new Dictionary<LootGroup, int>();
                int nulls = 0;
                for (int i = 0; i < Rolls; i++)
                {
                    var stack = roller.Roll(place, 0.5f);
                    if (stack == null) { nulls++; continue; }
                    seen.TryGetValue(stack.Def.Group, out int n);
                    seen[stack.Def.Group] = n + 1;
                }
                Expect(nulls == 0, $"{place}: {nulls} nulos");
                foreach (LootGroup group in Enum.GetValues(typeof(LootGroup)))
                {
                    seen.TryGetValue(group, out int n);
                    // La tabla, con el peso extra de cada grupo.
                    float got = 100f * n / Rolls, want = 100f * Share(place, group) * LootRoller.Frequency(group)
                        / LootProfile.For(place).Sum(p => p.Weight * LootRoller.Frequency(p.Group));
                    Expect(Math.Abs(got - want) <= Tolerance, $"{place} {group}: {got:0.00} frente a {want}");
                }
            }
        }

        public static (string Name, float Target, LootGroup[] Groups)[] Reference() => new[]
        {
            ("cuerpo a cuerpo", 23f, new[] { LootGroup.Melee }),
            ("supervivencia", 53f, new[] { LootGroup.Food, LootGroup.Drink, LootGroup.Scrap, LootGroup.Gear, LootGroup.Tool, LootGroup.Electronic, LootGroup.Medicine }),
            ("pistola", 3f, new[] { LootGroup.CommonGun }),
            ("munición y accesorios", 7f, new[] { LootGroup.Ammo, LootGroup.Attachment }),
            ("ropa, mochila y especial", 10.5f, new[] { LootGroup.Clothing, LootGroup.Backpack, LootGroup.Special }),
            ("arma de alta rareza", 1f, new[] { LootGroup.RareGun }),
        };

        public static float CivilShare(params LootGroup[] groups) =>
            Civil.Sum(c => c.Weight * Share(c.Place, groups)) / Civil.Sum(c => c.Weight);

        public static void Balance()
        {
            foreach (var row in Reference())
                Expect(Math.Abs(Share(LootPlace.Other, row.Groups) - row.Target) <= Tolerance, $"Other {row.Name}: {Share(LootPlace.Other, row.Groups)}");
            foreach (LootPlace place in Enum.GetValues(typeof(LootPlace)))
            {
                if (Armed.Contains(place)) continue;
                Expect(Share(place, LootGroup.Melee) >= 1.5f * Share(place, LootGroup.CommonGun, LootGroup.RareGun), $"{place}: poco cuerpo a cuerpo");
                if (place != LootPlace.Other && place != LootPlace.CarSport && place != LootPlace.Camp && place != LootPlace.Home)
                    Expect(Share(place, LootGroup.RareGun) == 0f, $"{place}: no debería dar armas raras");
            }
            float melee = CivilShare(LootGroup.Melee), pistol = CivilShare(LootGroup.CommonGun), rare = CivilShare(LootGroup.RareGun);
            Expect(melee >= 28f && melee <= 45f, $"civil melé {melee}");
            Expect(pistol >= 4f && pistol <= 12f, $"civil pistola {pistol}");
            Expect(rare < 1.5f, $"civil arma rara {rare}");
        }

        public static void Catalog()
        {
            Expect(WeaponCatalog.Joaat("weapon_pistol") == 453432689u, "Joaat de weapon_pistol");
            Expect(ItemCatalog.Items.Select(d => d.Id).Distinct().Count() == ItemCatalog.Items.Count, "ids repetidos");
            Expect(WeaponCatalog.Items.Select(d => d.Weapon).Distinct().Count() == WeaponCatalog.Items.Count, "hashes repetidos");
            foreach (var def in ItemCatalog.Items)
            {
                var back = ItemSerializer.Read(ItemSerializer.Write(new ItemStack(def, def.MaxStack) { Charge = 7 }));
                Expect(back != null && back.Def == def && back.Count == def.MaxStack && back.Charge == 7, $"ida y vuelta de {def.Id}");
            }
            Expect(ItemSerializer.Read("food_can:2:0:") is ItemStack can && can.Count == 2, "lectura de food_can");
            Expect(ItemSerializer.Read("garment:1:0:") != null, "lectura de garment");
        }
    }
}
