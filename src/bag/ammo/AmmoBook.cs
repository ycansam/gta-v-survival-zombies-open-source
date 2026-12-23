using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Bag
{
    /// <summary>Un arma que se tiene: puesta o guardada en un hueco.</summary>
    internal sealed class AmmoGun
    {
        public BagKind Kind;
        public int Key, Rounds;
        public uint Group;
        public string Name;

        public bool Carried => Kind == BagKind.Weapon;
    }

    /// <summary>Un montón de munición o cargadores de la mochila.</summary>
    internal sealed class AmmoStock
    {
        public int Slot, Count;
        public string ItemId;

        public int Rounds => Count * AmmoTable.RoundsPerUnit(ItemId);
    }

    /// <summary>Foto de las armas y la munición que se tienen, para relacionarlas sin preguntar al juego.</summary>
    internal sealed class AmmoBook
    {
        private readonly List<AmmoGun> _guns;
        private readonly List<AmmoStock> _stock;

        public AmmoBook(IEnumerable<AmmoGun> guns, IEnumerable<AmmoStock> stock)
        {
            _guns = guns.OrderByDescending(g => g.Carried).ToList();
            _stock = stock.ToList();
        }

        public AmmoGun Gun(BagItem item) => _guns.FirstOrDefault(g => g.Kind == item.Kind && g.Key == item.Key);

        public AmmoStock Stock(BagItem item) => item.Kind == BagKind.Stack ? _stock.FirstOrDefault(s => s.Slot == item.Key) : null;

        /// <summary>Los montones que recargan esa familia.</summary>
        public IEnumerable<AmmoStock> StockOf(AmmoFamily family) => _stock.Where(s => AmmoTable.OfItem(s.ItemId) == family);

        /// <summary>Las armas que usan esa familia, las puestas primero.</summary>
        public IEnumerable<AmmoGun> GunsOf(AmmoFamily family) => _guns.Where(g => AmmoTable.OfGroup(g.Group) == family);

        public int Reserve(AmmoFamily family) => StockOf(family).Sum(s => s.Rounds);

        /// <summary>Verdadero si uno es un arma y el otro munición que le vale.</summary>
        public bool Matches(BagItem selected, BagItem other) => Fits(Gun(selected), Stock(other)) || Fits(Gun(other), Stock(selected));

        private static bool Fits(AmmoGun gun, AmmoStock stock) =>
            gun != null && stock != null && AmmoTable.OfGroup(gun.Group) != null && AmmoTable.OfGroup(gun.Group) == AmmoTable.OfItem(stock.ItemId);
    }
}
