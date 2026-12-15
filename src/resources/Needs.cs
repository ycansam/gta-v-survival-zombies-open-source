using System;
using GTA;
using UltimoRefugio.Config;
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

            if (Food < NeedsSettings.ConsumeBelow && _inventory.TakeFood())
            {
                Food = Math.Min(100f, Food + NeedsSettings.FoodPortion);
                _community.Cheer(2);
                GTA.UI.Notification.Show("Coméis una ración.");
            }
            if (Water < NeedsSettings.ConsumeBelow && _inventory.TakeWater())
            {
                Water = Math.Min(100f, Water + NeedsSettings.WaterPortion);
                GTA.UI.Notification.Show("Bebéis agua.");
            }
            Suffer(player);
        }

        private void Suffer(Ped player)
        {
            if (Food > 0f && Water > 0f || Game.GameTime < _nextDamage) return;
            _nextDamage = Game.GameTime + NeedsSettings.DamageIntervalMs;
            player.ApplyDamage(NeedsSettings.Damage);
            _community.Cheer(-1);
            GTA.UI.Notification.Show(Water <= 0f ? "Te mueres de sed." : "Te mueres de hambre.");
        }
    }
}
