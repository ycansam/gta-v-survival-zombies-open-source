using GTA;
using GTA.Native;
using UltimoRefugio.Resources;
using UltimoRefugio.Weapons;

namespace UltimoRefugio.Bag
{
    /// <summary>Las armas de fuego que se llevan se cargan solas con la munición de la mochila.</summary>
    internal sealed class AmmoFeeder
    {
        private const int TickMs = 250;

        private readonly Inventory _inventory;
        private int _next;

        public AmmoFeeder(Inventory inventory) => _inventory = inventory;

        public void Update(Ped player)
        {
            if (Game.GameTime < _next || player.IsDead) return;
            _next = Game.GameTime + TickMs;
            foreach (uint weapon in WeaponNames.Known)
            {
                var family = AmmoTable.OfGroup(WeaponNames.Group(weapon));
                if (family == null || !Function.Call<bool>(Hash.HAS_PED_GOT_WEAPON, player, weapon, false)) continue;
                int rounds = AmmoFeed.Take(_inventory.Slots, family,
                    Function.Call<int>(Hash.GET_AMMO_IN_PED_WEAPON, player, weapon),
                    Function.Call<int>(Hash.GET_MAX_AMMO_IN_CLIP, player, weapon, true));
                if (rounds > 0) Function.Call(Hash.ADD_AMMO_TO_PED, player, weapon, rounds);
            }
        }
    }
}
