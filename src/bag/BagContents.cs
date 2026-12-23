using System;
using System.Collections.Generic;
using GTA;

namespace UltimoRefugio.Bag
{
    /// <summary>
    /// Lo que enseña la mochila, leído del personaje y de los huecos solo cuando hace falta: al abrir, tras una acción y, por si
    /// algo cambia solo, cada cuarto de segundo. Leerlo pregunta al juego por cada arma y prenda: no se hace por fotograma.
    /// </summary>
    internal sealed class BagContents
    {
        private const int MaxAgeMs = 250;
        private readonly Func<Ped, List<BagItem>> _items;
        private readonly Func<List<BagItem>, List<BagCell>> _cells;
        private readonly Func<List<BagItem>, AmmoBook> _ammo;
        private int _readAt;
        private bool _stale = true;

        public BagContents(Func<Ped, List<BagItem>> items, Func<List<BagItem>, List<BagCell>> cells, Func<List<BagItem>, AmmoBook> ammo)
        {
            _items = items;
            _cells = cells;
            _ammo = ammo;
        }

        public List<BagCell> Cells { get; private set; }

        public List<EquipSlot> Equipment { get; private set; }

        public AmmoBook Ammo { get; private set; }

        /// <summary>Algo ha cambiado (o la vista): releer en el próximo fotograma.</summary>
        public void Invalidate() => _stale = true;

        public void Refresh(Ped player, BagFilter filter, BagSort sort)
        {
            if (!_stale && Game.GameTime - _readAt < MaxAgeMs) return;
            _stale = false;
            _readAt = Game.GameTime;
            var items = _items(player);
            Cells = BagList.View(_cells(items), filter, sort);
            Equipment = EquipmentReader.Read(player, items);
            Ammo = _ammo(items);
        }
    }
}
