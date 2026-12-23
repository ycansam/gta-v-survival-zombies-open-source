using GTA;
using GTA.Native;

namespace UltimoRefugio.Saves
{
    /// <summary>
    /// Partida nueva: el personaje no arrastra nada de la anterior. La mochila y el ropero del mod ya nacen
    /// vacíos; aquí se quita lo que guarda el propio cuerpo en el juego.
    /// </summary>
    internal static class FreshStart
    {
        private const int Torso = 9, Backpack = 5;

        public static void Apply(Ped player)
        {
            player.Weapons.RemoveAll();
            player.Armor = 0;
            player.Health = player.MaxHealth;
            Function.Call(Hash.CLEAR_ALL_PED_PROPS, player);
            // Chaleco y mochila puestos; en el personaje de la historia no lo repone el creador.
            Function.Call(Hash.SET_PED_COMPONENT_VARIATION, player, Torso, 0, 0, 0);
            Function.Call(Hash.SET_PED_COMPONENT_VARIATION, player, Backpack, 0, 0, 0);
            UltimoRefugio.Diagnostics.StuckLog.Trace("partida nueva: armas, blindaje y prendas a cero");
        }
    }
}
