using System;
using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Items
{
    /// <summary>Elige objetos para un lugar según su perfil, su calidad y la rareza de cada objeto.</summary>
    internal sealed class LootRoller
    {
        private readonly Func<double> _random;

        public LootRoller(Func<double> random) => _random = random;

        /// <summary>
        /// <paramref name="quality"/> va de 0 (ruinas) a 1 (instalación bien guardada): sube la parte de
        /// los objetos raros sin quitar nunca los comunes. Devuelve nulo si el lugar no tiene nada que dar.
        /// </summary>
        public ItemStack Roll(LootPlace place, float quality) => Roll(place, quality, out _);

        /// <summary>Igual que <see cref="Roll(LootPlace, float)"/>; si sale un arma, la devuelve en <paramref name="weapon"/> (y el objeto es nulo).</summary>
        public ItemStack Roll(LootPlace place, float quality, out uint weapon)
        {
            weapon = 0;
            var category = Pick(LootProfile.For(place).Select(p => (p.Category, p.Weight)).ToList(), c => c.Weight).Category;
            if (category == ItemCategory.Weapon)
            {
                weapon = WeaponLoot.Pick(place, _random);
                return null;
            }
            var candidates = ItemCatalog.Items.Where(d => d.Category == category).ToList();
            if (candidates.Count == 0) return null;
            float boost = Math.Max(0f, Math.Min(1f, quality));
            var def = Pick(candidates, d => RarityInfo.Weight(d.Rarity) * (1f + boost * (int)d.Rarity) * RarityProfile.Factor(place, d.Rarity));
            return new ItemStack(def, Amount(def));
        }

        private int Amount(ItemDef def)
        {
            if (def.MaxStack <= 1) return 1;
            int max = Math.Max(1, def.MaxStack / (2 + (int)def.Rarity * 2));
            return 1 + (int)(_random() * max);
        }

        private T Pick<T>(IList<T> options, Func<T, float> weight)
        {
            double roll = _random() * options.Sum(weight);
            foreach (var option in options)
            {
                roll -= weight(option);
                if (roll < 0) return option;
            }
            return options[options.Count - 1];
        }
    }
}
