using System;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Items;
using UltimoRefugio.Resources;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Events
{
    /// <summary>Botín de un nido quemado: más y mejor cuanto mayor es el nido. Lo que no cabe se queda en el suelo.</summary>
    internal sealed class NestReward
    {
        private readonly Inventory _inventory;
        private readonly Action<ItemStack, Vector3> _drop;
        private readonly LootRoller _roller = new LootRoller(() => Spawn.Range(0f, 1f));

        public NestReward(Inventory inventory, Action<ItemStack, Vector3> drop)
        {
            _inventory = inventory;
            _drop = drop;
        }

        public string Give(NestTier tier, Vector3 at)
        {
            _inventory.Food += 2;
            _inventory.Medicine += 1;
            var names = new System.Collections.Generic.List<string>();
            for (int i = 0; i < tier.Rolls; i++)
            {
                var stack = _roller.Roll(LootPlace.Infected, tier.Quality);
                if (stack == null) continue;
                names.Add(stack.Def.Name);
                // Armas y ropa van al suelo: se equipan o van al ropero al cogerlas.
                bool loose = stack.Def.IsWeapon || stack.Def.Category == ItemCategory.Clothing;
                if (loose || !_inventory.Slots.TryAdd(stack)) _drop?.Invoke(stack, at);
            }
            return names.Count == 0 ? "" : " " + string.Join(", ", names) + ".";
        }
    }
}
