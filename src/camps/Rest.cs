using GTA;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Resources;

namespace UltimoRefugio.Camps
{
    /// <summary>Dormir (en cama o en el vehículo) y amanecer: fundido a negro, las 7:00 y curado.</summary>
    internal sealed class Rest : UltimoRefugio.Actions.ILongAction
    {
        private const int SettleMs = 3000, FadeMs = 1500, SleepMs = 2500;

        private readonly Inventory _inventory;
        private bool _asleep;
        private int _wakeAt, _fadeAt, _health;
        private IRestSpot _spot;

        public Rest(Inventory inventory) => _inventory = inventory;

        public bool Busy { get; private set; }

        /// <summary>Acostándose: todavía se puede cancelar y no se ha cobrado nada.</summary>
        public bool Settling { get; private set; }

        public bool Working => Settling;

        /// <summary>Desde el anochecer hasta el amanecer.</summary>
        public static bool Offered
        {
            get
            {
                int hour = Function.Call<int>(Hash.GET_CLOCK_HOURS);
                return hour >= 20 || hour < 6;
            }
        }

        public void Start(Ped player, IRestSpot spot)
        {
            string refusal = spot.Refusal(player);
            if (refusal != null) UltimoRefugio.Ui.Notices.Fail(refusal);
            else if (_inventory.Wealth < spot.Price) UltimoRefugio.Ui.Notices.Fail($"Te faltan {spot.Price - _inventory.Wealth} de valor en objetos.");
            else
            {
                Busy = Settling = true;
                _asleep = false;
                _spot = spot;
                _fadeAt = Game.GameTime + SettleMs;
                _health = player.Health;
            }
        }

        /// <summary>Cancelar o recargar: la pantalla no se queda en negro y, sin haber dormido, no se cobra.</summary>
        public void Abort()
        {
            if (!Busy) return;
            bool faded = !Settling;
            Busy = Settling = false;
            if (!faded) return;
            if (!_asleep) _inventory.Materials += _spot.Price;
            Screen.FadeIn(FadeMs);
        }

        /// <summary>Verdadero en el momento de despertar.</summary>
        public bool Update(Ped player)
        {
            if (!Busy) return false;
            if (Settling)
            {
                Settle(player);
                return false;
            }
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
            // En el vehículo no se tocan sus tareas: sigue sentado donde estaba.
            if (!player.IsInVehicle()) player.Task.ClearAll();
            Screen.FadeIn(FadeMs);
            return true;
        }

        private void Settle(Ped player)
        {
            bool cancelled = UltimoRefugio.Ui.Pointer.JustPressed(Control.FrontendCancel);
            string reason = cancelled || player.Health < _health ? "Te quedas sin dormir." : _spot.Interruption(player);
            if (reason != null)
            {
                Abort();
                UltimoRefugio.Ui.Notices.Warn(reason);
                return;
            }
            float left = System.Math.Max(0, _fadeAt - Game.GameTime);
            UltimoRefugio.Ui.ActionBar.Draw(_spot.Label, left / 1000f, 1f - left / SettleMs);
            if (left > 0) return;
            if (!_inventory.TakeMaterials(_spot.Price)) { Abort(); return; }
            Settling = false;
            Screen.FadeOut(FadeMs);
        }
    }
}
