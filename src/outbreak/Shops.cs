using System.Collections.Generic;
using System.Linq;
using GTA;

namespace UltimoRefugio.Scenario
{
    /// <summary>Quita a los dependientes, que el juego crea como personajes protegidos.</summary>
    internal sealed class Shops
    {
        private const float Radius = 120f;

        private static readonly HashSet<int> Clerks = new HashSet<int>(new[]
        {
            "mp_m_shopkeep_01", "s_m_y_ammucity_01", "s_m_m_ammucountry", "s_f_y_shop_low", "s_f_y_shop_mid",
            "s_f_m_shop_high", "s_m_m_hairdress_01", "s_f_m_fembarber", "u_m_y_tattoo_01", "s_m_y_barman_01",
            "s_f_y_bartender_01", "s_m_m_autoshop_01", "s_m_m_autoshop_02", "s_m_y_busboy_01", "s_m_y_waiter_01",
            "s_f_y_sweatshop_01", "a_m_y_busicas_01",
        }.Select(name => Game.GenerateHash(name)));

        public void Sweep(Ped player)
        {
            foreach (var ped in World.GetNearbyPeds(player, Radius))
                if (Clerks.Contains(ped.Model.Hash)) ped.Delete();
        }
    }
}
