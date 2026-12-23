using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using UltimoRefugio.Actions;
using UltimoRefugio.Config;

namespace UltimoRefugio.Ui
{
    /// <summary>Anula cada fotograma los controles de GTA que comparten tecla o botón con el mod.</summary>
    internal static class KeyShield
    {
        // Cruceta abajo (mochila) es también la rueda de personajes.
        private const int CharacterWheel = 19;
        private const float VehicleReach = 6f;
        private const int LookMs = 250;

        private static List<Clash> _clashes;
        private static int _nextLook;
        private static bool _nearVehicle;

        /// <summary>Tras releer teclas.ini.</summary>
        public static void Reload() => _clashes = null;

        /// <param name="player">El jugador.</param>
        public static void Frame(Ped player)
        {
            if (Game.LastInputMethod == InputMethod.GamePad) { Disable(CharacterWheel); return; }
            if (_clashes == null)
                _clashes = KeyBindings.Defaults.SelectMany(d => GtaClashes.Of(Controls.Bindings.Of(d.Id))).ToList();
            if (Game.GameTime >= _nextLook)
            {
                _nextLook = Game.GameTime + LookMs;
                _nearVehicle = player.IsInVehicle() || World.GetClosestVehicle(player.Position, VehicleReach) != null;
            }
            bool interaction = InteractionArbiter.Winner != null || StateTable.IsLongAction(UiModal.State);
            foreach (var clash in _clashes)
                if (clash.When == ShieldWhen.Always || clash.When == ShieldWhen.Interaction && interaction
                    || clash.When == ShieldWhen.NearVehicle && _nearVehicle)
                    Disable(clash.Control);
        }

        private static void Disable(int control) => Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, control, true);
    }
}
