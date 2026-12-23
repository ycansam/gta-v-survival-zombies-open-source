using GTA;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>Golpe cuerpo a cuerpo de un infectado: al jugador se le descuenta su ropa antes de aplicarlo.</summary>
    internal static class ZombieHit
    {
        // Resto del redondeo: con golpes de 4 o 5 puntos, truncar cada vez falsearía el porcentaje.
        private static int _carry;

        public static void Apply(Ped target, int damage)
        {
            if (target != Game.Player.Character)
            {
                target.ApplyDamage(damage);
                return;
            }
            int percent = ClothingProtection.Total(target);
            int scaled = damage * (100 - percent) + _carry;
            int final = scaled / 100;
            _carry = scaled % 100;
            int health = target.Health, armor = target.Armor;
            if (final > 0) target.ApplyDamage(final);
            // Ya viene descontado: el guardián de daño no debe devolverlo otra vez.
            DamageGuard.Settled(health - target.Health);
            StuckLog.Trace($"golpe zombi: daño={damage} protección={percent}% final={final} salud={health}->{target.Health} blindaje={armor}->{target.Armor}");
        }
    }
}
