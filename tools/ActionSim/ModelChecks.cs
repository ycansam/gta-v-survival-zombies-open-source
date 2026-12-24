using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Actions;
using UltimoRefugio.Bag;
using UltimoRefugio.Items;
using UltimoRefugio.Ui;

namespace ActionSim
{
    internal static class ModelChecks
    {
        private sealed class Work : ILongAction
        {
            public int Aborts;
            public bool Working { get; set; }
            public void Abort() { Aborts++; Working = false; }
        }

        public static void Run(Action<bool, string> check)
        {
            Cancellation(check);
            Trade(check);
            View(check);
            Screen(check);
        }

        private static void Cancellation(Action<bool, string> check)
        {
            var search = new Work { Working = true };
            var repair = new Work();
            var all = new LongActions();
            all.Add(search);
            all.Add(repair);
            check(all.Busy, "hay tarea");
            check(all.AbortAll() && !all.Busy, "cancelar libera");
            check(!all.AbortAll() && search.Aborts == 1 && repair.Aborts == 0, "se cancela una sola vez y solo lo que está en marcha");
        }

        private static void Trade(Action<bool, string> check)
        {
            var can = ItemCatalog.Get("food_can");
            var bag = new SlotInventory(2, 100f);
            bag.TryAdd(new ItemStack(can, 2));
            int Count() => bag.Count("food_can");
            check(!Exchange.Atomic(bag, () => { bag.Remove("food_can", 2); return false; }) && Count() == 2, "trueque fallido deja todo como estaba");
            check(!Exchange.Atomic(bag, () => { bag.TryAdd(new ItemStack(can, 1)); return bag.TryAdd(new ItemStack(can, 500)); }) && Count() == 2,
                "entrega a medias no duplica ni se queda");
            check(Exchange.Atomic(bag, () => bag.Remove("food_can", 1)) && Count() == 1, "trueque bueno se conserva");
            var pistol = ItemCatalog.Get("wpn_pistol");
            var old = new ItemStack(pistol) { Condition = 25 };
            check(ItemCondition.Value(old) == pistol.Value && ItemCondition.Name(old) == null, "las armas no se desgastan");
        }

        private static void View(Action<bool, string> check)
        {
            BagCell Cell(int slot, string name, ItemCategory category, float weight) => new BagCell
            {
                Slot = slot,
                Item = name == null ? (BagItem?)null : new BagItem { Label = name + "  x2  [Común]", Category = category, UnitWeight = weight, Count = 2 },
            };
            var cells = new List<BagCell>
            {
                Cell(0, "Venda", ItemCategory.Medicine, 0.1f), Cell(1, null, 0, 0f), Cell(2, "Chatarra", ItemCategory.Scrap, 1f),
                Cell(3, "Agua", ItemCategory.Drink, 0.5f),
            };
            string Names(BagFilter f, BagSort s) => string.Join(",", BagList.View(cells, f, s).Select(c => c.Item?.Name ?? "-"));
            check(Names(BagFilter.All, BagSort.Slots) == "Venda,-,Chatarra,Agua", "vista por huecos");
            check(Names(BagFilter.Consumables, BagSort.Slots) == "Venda,Agua", "filtro de consumibles");
            check(Names(BagFilter.All, BagSort.Name) == "Agua,Chatarra,Venda", "orden por nombre");
            check(Names(BagFilter.All, BagSort.Weight) == "Chatarra,Agua,Venda", "orden por peso");
            check(cells[1].Item == null && cells[2].Slot == 2, "la vista no mueve los huecos");
            foreach (ItemCategory category in Enum.GetValues(typeof(ItemCategory)))
                check(BagList.GroupOf(category) != BagFilter.All && CategoryNames.Of(category).Length > 0, $"{category} sin filtro o nombre");
        }

        private static void Screen(Action<bool, string> check)
        {
            foreach (float aspect in new[] { 16f / 9f, 16f / 10f, 21f / 9f, 32f / 9f })
            foreach (string scale in new[] { "0.8", "1.0", "1,08", "5" })
            {
                var canvas = new Canvas();
                canvas.Read(new[] { "escala_interfaz=" + scale, "escala_texto=" + scale });
                canvas.SetAspect(aspect);
                // Lo más pegado a cada borde: HUD (x 1264), panel de la mochila (y 46) y tira de controles (y 720).
                check(canvas.X(16f) >= 0f && canvas.X(1264f) <= 1280f && canvas.Y(26f) >= 0f && canvas.Y(720f) <= 720f,
                    $"fuera de pantalla con escala {scale} y aspecto {aspect:0.00}");
                check(Math.Abs(canvas.DesignX(canvas.X(100f)) - 100f) < 0.01f && Math.Abs(canvas.DesignY(canvas.Y(100f)) - 100f) < 0.01f, "ida y vuelta del ratón");
            }
        }
    }
}
