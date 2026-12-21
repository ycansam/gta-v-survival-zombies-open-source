using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;

namespace UltimoRefugio.Refuges
{
    /// <summary>
    /// Comprueba y cobra una lista cualquiera de materiales con lo que lleva el jugador y lo que hay en el maletero y el
    /// interior de su coche personal. Se gasta primero de la mochila.
    /// </summary>
    internal sealed class MaterialLedger
    {
        private readonly Inventory _inventory;
        private readonly Func<IEnumerable<SlotInventory>> _carBoxes;

        public MaterialLedger(Inventory inventory, Func<IEnumerable<SlotInventory>> carBoxes)
        {
            _inventory = inventory;
            _carBoxes = carBoxes;
        }

        public List<MaterialLine> Check(IEnumerable<(string Id, int Count)> cost)
        {
            var boxes = _carBoxes().ToList();
            return cost.Select(m => new MaterialLine
            {
                Name = ItemCatalog.Get(m.Id)?.Name ?? m.Id,
                Need = m.Count,
                InBag = _inventory.Slots.Count(m.Id),
                InCar = boxes.Sum(b => b.Count(m.Id)),
            }).ToList();
        }

        public bool CanPay(IEnumerable<(string Id, int Count)> cost) => Check(cost).All(l => l.Met);

        /// <summary>Gasta el coste (mochila primero, luego el coche); falso sin tocar nada si falta algo.</summary>
        public bool Pay(IEnumerable<(string Id, int Count)> cost)
        {
            var list = cost.ToList();
            if (!CanPay(list)) return false;
            var boxes = _carBoxes().ToList();
            foreach (var (id, count) in list)
            {
                int fromBag = Math.Min(count, _inventory.Slots.Count(id));
                _inventory.Slots.Remove(id, fromBag);
                int left = count - fromBag;
                foreach (var box in boxes)
                {
                    if (left <= 0) break;
                    int take = Math.Min(left, box.Count(id));
                    box.Remove(id, take);
                    left -= take;
                }
            }
            return true;
        }
    }
}
