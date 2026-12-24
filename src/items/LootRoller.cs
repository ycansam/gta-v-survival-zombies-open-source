using System;
using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Items
{
    /// <summary>Elige objetos para un lugar según su perfil, su calidad y la rareza de cada objeto.</summary>
    internal sealed class LootRoller
    {
        /// <summary>Qué armas admite la instalación; la fija el arranque (las de contenido ausente no salen).</summary>
        public static Func<uint, bool> WeaponAllowed = _ => true;

        private readonly Func<double> _random;

        public LootRoller(Func<double> random) => _random = random;

        /// <summary>
        /// <paramref name="quality"/> va de 0 (ruinas) a 1 (instalación bien guardada): sube la parte de
        /// los objetos raros sin quitar nunca los comunes. Devuelve nulo si el lugar no tiene nada que dar.
        /// </summary>
        public ItemStack Roll(LootPlace place, float quality) =>
            RollGroup(place, Pick(LootProfile.For(place).ToList(), p => p.Weight * Frequency(p.Group)).Group, quality);

        /// <summary>Como <see cref="Roll(LootPlace, float)"/> pero pesando cada grupo por el mueble; nulo si no encaja ninguno.</summary>
        public ItemStack Roll(LootPlace place, Func<LootGroup, float> factor, float quality)
        {
            var rows = LootProfile.For(place).Where(p => factor(p.Group) > 0f).ToList();
            // Cajones, escritorios y cajas fuertes guardan cosas personales en cualquier sitio.
            if (factor(LootGroup.Special) > 1f && rows.All(p => p.Group != LootGroup.Special)) rows.Add((LootGroup.Special, 4f));
            return rows.Count == 0 ? null : RollGroup(place, Pick(rows, p => p.Weight * factor(p.Group) * Frequency(p.Group)).Group, quality);
        }

        internal static float Frequency(LootGroup group) => Config.LootTuning.Get("grupo_", group)
            * (group == LootGroup.Drink ? Config.BalanceSettings.DrinkBoost
                : group == LootGroup.Fuel ? Config.BalanceSettings.FuelBoost : 1f);

        /// <summary>Un objeto de un grupo concreto; las armas de fuego salen casi siempre descargadas.</summary>
        public ItemStack RollGroup(LootPlace place, LootGroup group, float quality)
        {
            var candidates = LootPools.For(place, group).Where(d => !d.IsWeapon || WeaponAllowed(d.Weapon)).ToList();
            if (candidates.Count == 0) return null;
            float boost = Math.Max(0f, Math.Min(1f, quality));
            var def = Pick(candidates, d => RarityInfo.Weight(d.Rarity) * (1f + boost * (int)d.Rarity)
                * RarityProfile.Factor(place, d.Rarity) * ItemAffinity.Factor(place, d.Id));
            var stack = new ItemStack(def, Amount(def));
            if (def.IsWeapon && group != LootGroup.Melee) stack.Charge = _random() < 0.8 ? 0 : 12;
            // La llave recuerda de qué edificio es (1..10).
            if (def.Id == "key_site") stack.Charge = 1 + (int)(_random() * 10);
            if (ItemCondition.Tracks(def)) stack.Condition = ItemCondition.Roll(_random(), quality);
            return stack;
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
