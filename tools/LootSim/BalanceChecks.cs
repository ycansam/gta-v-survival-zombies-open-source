using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Config;
using UltimoRefugio.Containers;
using UltimoRefugio.Events.Supply;
using UltimoRefugio.Items;
using UltimoRefugio.Stories;

namespace LootSim
{
    /// <summary>Límites de valiosos, regeneración de celdas y zonas.</summary>
    internal static class BalanceChecks
    {
        public static void Run(IList<string> failures)
        {
            void Check(bool ok, string what) { if (!ok) failures.Add("equilibrio: " + what); }

            int now = 0;
            var ledger = new RareLedger(() => now);
            Check(Enumerable.Range(0, 10).Count(_ => ledger.TryTake("z")) == BalanceSettings.RarePerZone, "tope por zona");
            var copy = new RareLedger(() => now);
            copy.Load(ledger.SaveLine.Split('=')[1].Split(','));
            Check(!copy.TryTake("z"), "el tope sobrevive a cargar");
            now += BalanceSettings.RarePeriodSeconds;
            Check(copy.TryTake("z"), "periodo nuevo");

            now = 0;
            var cells = new CellMemory(() => now);
            Check(cells.Claim("1_1", out int first) && first == 0 && !cells.Claim("1_1", out _), "celda una vez");
            var loaded = new CellMemory(() => now);
            loaded.Load(cells.SaveLine.Split('=')[1].Split(','));
            Check(!loaded.Claim("1_1", out _), "celda tras cargar");
            loaded.Load(new[] { "2_2" });
            Check(!loaded.Claim("2_2", out _), "partida antigua");
            now += BalanceSettings.CellRegenSeconds;
            Check(loaded.Claim("2_2", out int second) && second == 1, "reposición");

            var store = new ContainerStore(() => 3);
            for (int i = 0; i < 3000; i++)
            {
                var box = store.Get("r#" + i, 0, ContainerKind.Safe, LootPlace.MilArmory, 1f);
                int rare = Enumerable.Range(0, box.Size).Count(s => box[s] != null && RareLedger.IsRare(box[s]));
                if (rare > BalanceSettings.RarePerContainer) { Check(false, "valiosos por mueble"); break; }
            }
            var stories = new StoryLedger();
            var given = Enumerable.Range(0, 10).Select(i => stories.Claim(i)).Where(x => x != null).ToList();
            Check(given.Count == StoryLedger.Uniques.Length && given.Distinct().Count() == given.Count, "piezas únicas una vez");
            var again = new StoryLedger();
            again.Load(stories.SaveLine.Split('=')[1].Split(','));
            Check(again.Claim(0) == null, "únicas tras cargar");
            Check(StoryLedger.Uniques.All(u => ItemCatalog.Get(u) != null) && CorpseRole.PersonalItems.All(u => ItemCatalog.Get(u) != null), "objetos especiales en el catálogo");
            var roller = new LootRoller(new Random(5).NextDouble);
            foreach (var model in CorpseRole.Models.Concat(new[] { "otro" }))
            {
                var role = CorpseRole.Of(model);
                Check(Enumerable.Range(0, 200).Any(_ => roller.Roll(role.Place, role.Factor, 0.1f) != null), "cadáver sin nada posible " + model);
                Check(role.Uniform == null || ItemCatalog.Get(role.Uniform) != null, "uniforme " + model);
            }

            LootTuning.Parse(new[] { "# nota", "dificultad=2", "peso_legendario=0", "tiempo_busqueda = 0,5" });
            Check(LootTuning.Rolls(6) == 3 && RarityInfo.Weight(Rarity.Legendary) == 0f, "ajustes del archivo");
            Check(SearchSettings.Ms(SearchKind.Crate) == 0, "registro instantáneo");
            LootTuning.Parse(new[] { "grupo_food=0", "tiempo_crate=2" });
            var none = new LootRoller(new Random(2).NextDouble);
            Check(Enumerable.Range(0, 500).All(_ => none.Roll(LootPlace.Kitchen, 0.3f).Def.Group != LootGroup.Food), "ajuste por grupo");
            Check(SearchSettings.Ms(SearchKind.Crate) == 0, "instantáneo aunque se ajuste");
            foreach (LootPlace place in Enum.GetValues(typeof(LootPlace)))
                Check(ClothingSets.Of(place).All(id => ItemCatalog.Get(id) != null), "conjunto de " + place);
            LootTuning.Parse(new string[0]);
            Check(LootTuning.Rolls(6) == 6 && RarityInfo.Weight(Rarity.Legendary) > 0f, "ajustes de serie");
            foreach (var kind in SupplyCatalog.All)
                Check(kind.Rolls > 0 && LootProfile.For(kind.Place).Count > 0, "suceso " + kind.Name);

            foreach (ZoneKind zone in Enum.GetValues(typeof(ZoneKind)))
                Check(ZoneProfile.Places(zone).Length > 0 && ZoneProfile.Density(zone) > 0f, "zona " + zone);
        }
    }
}
