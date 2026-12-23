using System;
using GTA;
using UltimoRefugio.Config;
using UltimoRefugio.Items;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.Resources
{
    /// <summary>Hambre y sed: se consume de la despensa solo al bajar del umbral.</summary>
    internal sealed class Needs
    {
        private readonly Inventory _inventory;
        private readonly Community _community;
        private int _last;
        private int _nextDamage;

        public Needs(Inventory inventory, Community community)
        {
            _inventory = inventory;
            _community = community;
        }

        public float Food { get; set; } = 100f;
        public float Water { get; set; } = 100f;

        public void Update(Ped player)
        {
            float minutes = _last == 0 ? 0f : Math.Min(Game.GameTime - _last, 2000) / 60000f;
            _last = Game.GameTime;
            float rate = 1f + _community.Members.Count * NeedsSettings.ExtraPerCompanion;
            Food = Math.Max(0f, Food - minutes * rate * 100f / NeedsSettings.FoodMinutes);
            Water = Math.Max(0f, Water - minutes * rate * 100f / NeedsSettings.WaterMinutes);

            if (Food < NeedsSettings.ConsumeBelow && _inventory.TakeFood() is ItemStack ration)
            {
                Eat(ration, player);
                _community.Cheer(2);
                UltimoRefugio.Ui.Notices.Good("Coméis una ración.");
            }
            if (Water < NeedsSettings.ConsumeBelow && _inventory.TakeWater() is ItemStack drink)
            {
                Drink(drink, player);
                UltimoRefugio.Ui.Notices.Good("Bebéis agua.");
            }
            Suffer(player);
        }

        public void Eat(ItemStack stack, Ped player) =>
            Food = Math.Min(100f, Food + NeedsSettings.FoodPortion * Digest(stack, player));

        public void Drink(ItemStack stack, Ped player) =>
            Water = Math.Min(100f, Water + NeedsSettings.WaterPortion * Digest(stack, player));

        // Devuelve la parte que alimenta y aplica el daño de lo que está en mal estado.
        private static float Digest(ItemStack stack, Ped player)
        {
            var (portion, damage) = Consumption.Of(stack.Condition);
            if (damage > 0)
            {
                player.ApplyDamage(damage);
                UltimoRefugio.Ui.Notices.Warn("Estaba en mal estado: te sienta mal.");
            }
            return portion;
        }

        private void Suffer(Ped player)
        {
            if (Food > 0f && Water > 0f || Game.GameTime < _nextDamage) return;
            _nextDamage = Game.GameTime + NeedsSettings.DamageIntervalMs;
            player.ApplyDamage(NeedsSettings.Damage);
            _community.Cheer(-1);
            UltimoRefugio.Ui.Notices.Warn(Water <= 0f ? "Te mueres de sed." : "Te mueres de hambre.");
        }
    }
}
