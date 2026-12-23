using GTA;

namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>Devuelve al jugador la parte del daño que su ropa evita: lee la salud cada fotograma y repone el porcentaje perdido.</summary>
    internal sealed class DamageGuard
    {
        private const int RefreshMs = 1000;
        private int _last = -1, _percent, _nextRead;
        private static int _settled;

        public int Percent => _percent;

        /// <summary>Daño ya reducido en origen (<see cref="ZombieHit"/>): no se le devuelve nada.</summary>
        public static void Settled(int lost) => _settled += lost;

        public void Update(Ped player)
        {
            if (player == null || !player.Exists() || player.IsDead) { _last = -1; _settled = 0; return; }
            int now = Game.GameTime;
            if (now >= _nextRead) { _percent = ClothingProtection.Total(player); _nextRead = now + RefreshMs; }
            int health = player.Health;
            int settled = _settled;
            _settled = 0;
            if (_last >= 0 && health < _last - settled && _percent > 0)
            {
                int lost = _last - health - settled;
                // Una caída enorme de golpe no es daño (cambio de modelo, muerte): no se toca.
                if (lost <= player.MaxHealth / 2)
                {
                    int give = lost * _percent / 100;
                    if (give > 0 && health + give > Character.Wardrobe.Floor)
                    {
                        player.Health = health + give;
                        health += give;
                    }
                }
            }
            _last = health;
        }
    }
}
