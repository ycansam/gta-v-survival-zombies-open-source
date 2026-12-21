using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Resources;

namespace UltimoRefugio.Camps
{
    /// <summary>Alquilar una cama y amanecer: fundido a negro, las 7:00 y curado.</summary>
    internal sealed class Rest
    {
        public const int Price = 4;
        private const int FadeMs = 1500, SleepMs = 2500;
        private const float Safe = 30f;

        private readonly Inventory _inventory;
        private bool _asleep;
        private int _wakeAt;
        private Bed _bed;

        public Rest(Inventory inventory) => _inventory = inventory;

        public bool Busy { get; private set; }

        /// <summary>Desde el anochecer hasta el amanecer.</summary>
        public static bool Offered
        {
            get
            {
                int hour = Function.Call<int>(Hash.GET_CLOCK_HOURS);
                return hour >= 20 || hour < 6;
            }
        }

        public void Start(Ped player, Bed bed)
        {
            bool danger = player.IsInCombat || World.GetNearbyPeds(player, Safe).Any(p =>
                p.Exists() && !p.IsDead && p.GetRelationshipWithPed(player) == Relationship.Hate);
            if (danger) Notification.Show("Con peligro cerca no se duerme.");
            else if (!_inventory.TakeMaterials(Price)) Notification.Show($"Te faltan {Price - _inventory.Wealth} de valor en objetos.");
            else
            {
                Busy = true;
                _asleep = false;
                _bed = bed;
                Screen.FadeOut(FadeMs);
            }
        }

        /// <summary>Verdadero en el momento de despertar.</summary>
        public bool Update(Ped player)
        {
            if (!Busy) return false;
            if (!_asleep)
            {
                if (!Screen.IsFadedOut) return false;
                _asleep = true;
                _wakeAt = Game.GameTime + SleepMs;
                Function.Call(Hash.SET_CLOCK_TIME, 7, 0, 0);
                player.Health = player.MaxHealth;
                player.ClearBloodDamage();
                return false;
            }
            if (Game.GameTime < _wakeAt) return false;
            Busy = false;
            player.Task.ClearAll();
            Screen.FadeIn(FadeMs);
            return true;
        }
    }
}
