using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Character.FirstPerson
{
    /// <summary>Detecta por la salud cuándo el jugador conecta un golpe y cuándo lo recibe.</summary>
    internal sealed class BlowSensor
    {
        private const int SwingTailMs = 350, MinHurt = 3;
        private const float Reach = 3f;
        private readonly Dictionary<int, int> _health = new Dictionary<int, int>();
        private int _swingUntil, _own = -1;

        public bool Landed(Ped player)
        {
            if (Function.Call<bool>(Hash.IS_PED_PERFORMING_MELEE_ACTION, player)) _swingUntil = Game.GameTime + SwingTailMs;
            if (Game.GameTime >= _swingUntil) { _health.Clear(); return false; }
            bool landed = false;
            foreach (var ped in World.GetNearbyPeds(player, Reach))
            {
                int health = ped.Health;
                if (_health.TryGetValue(ped.Handle, out var before) && health < before) landed = true;
                _health[ped.Handle] = health;
            }
            return landed;
        }

        public bool Hurt(Ped player)
        {
            int now = player.Health + player.Armor;
            bool hurt = _own >= 0 && _own - now >= MinHurt;
            _own = now;
            return hurt;
        }

        public void Reset()
        {
            _health.Clear();
            _swingUntil = 0;
            _own = -1;
        }
    }
}
