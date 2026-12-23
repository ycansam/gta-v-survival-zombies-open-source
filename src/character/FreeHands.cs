using GTA;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Diagnostics;
using UltimoRefugio.Scenario;

namespace UltimoRefugio.Character
{
    /// <summary>
    /// En interiores (la casa de Franklin) y zonas seguras el jugador puede pegar y disparar: se reactivan los
    /// controles de ataque que el juego haya apagado. Deja traza de lo que encontró apagado al pulsar atacar.
    /// </summary>
    internal static class FreeHands
    {
        // Atacar, apuntar, rueda de armas y cuerpo a cuerpo.
        private static readonly int[] Controls = { 24, 25, 37, 69, 92, 140, 141, 142, 257, 263, 264 };
        private static int _nextTrace;

        /// <summary>Cada fotograma sin paneles abiertos.</summary>
        public static void Apply(Ped player)
        {
            bool indoors = Indoors.Is(player);
            if (!indoors && !SafeZones.Contains(player.Position)) return;
            Trace(player, indoors);
            foreach (var control in Controls) Function.Call(Hash.ENABLE_CONTROL_ACTION, 0, control, true);
            Function.Call(Hash.SET_PED_CAN_SWITCH_WEAPON, player, true);
        }

        private static void Trace(Ped player, bool indoors)
        {
            if (Game.GameTime < _nextTrace || !Pressed(24) && !Pressed(140)) return;
            _nextTrace = Game.GameTime + 5000;
            StuckLog.Trace($"ataque en zona: interior={(indoors ? "sí" : "no")} " +
                $"atacar={Enabled(24)} golpe={Enabled(140)} " +
                $"arma={Function.Call<uint>(Hash.GET_SELECTED_PED_WEAPON, player)}");
        }

        private static bool Pressed(int control) => Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, control);

        private static bool Enabled(int control) => Function.Call<bool>(Hash.IS_CONTROL_ENABLED, 0, control);
    }
}
