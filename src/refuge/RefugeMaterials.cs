using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Config;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;

namespace UltimoRefugio.Refuges
{
    /// <summary>Un material del coste del refugio: lo que hace falta y de dónde sale lo que se tiene.</summary>
    internal sealed class MaterialLine
    {
        public string Name;
        public int Need, InBag, InCar;
        public bool Met => InBag + InCar >= Need;
    }

    /// <summary>Comprueba y cobra el coste del refugio con lo que lleva el jugador y lo que hay en el coche personal.</summary>
    internal sealed class RefugeMaterials
    {
        private readonly MaterialLedger _ledger;

        /// <param name="carBoxes">Contenedores del coche personal si está a mano; vacío si no.</param>
        public RefugeMaterials(Inventory inventory, Func<IEnumerable<SlotInventory>> carBoxes) =>
            _ledger = new MaterialLedger(inventory, carBoxes);

        public List<MaterialLine> Check() => _ledger.Check(RefugeCost.Materials);

        public bool CanPay() => _ledger.CanPay(RefugeCost.Materials);

        /// <summary>Gasta el coste (mochila primero, luego el coche); falso sin tocar nada si falta algo.</summary>
        public bool Pay() => _ledger.Pay(RefugeCost.Materials);
    }
}
