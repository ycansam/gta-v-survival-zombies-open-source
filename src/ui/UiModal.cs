using System;
using GTA;
using GTA.Native;
using UltimoRefugio.Actions;

namespace UltimoRefugio.Ui
{
    /// <summary>
    /// Gestor único de estados: con lo que hay abierto o en marcha (<see cref="Register"/>) decide el estado
    /// (<see cref="State"/>) y qué acciones valen (<see cref="Allows"/>, tabla en <see cref="StateTable"/>).
    /// <see cref="Open"/> dice si la entrada es de la interfaz; <see cref="Active"/> añade unos fotogramas tras cerrarse,
    /// para que la pulsación que cerró no dispare otra acción.
    /// </summary>
    internal static class UiModal
    {
        private const int SettleFrames = 6;
        private static Func<StateFlags> _probe;
        private static int _lastOpenFrame = -100;

        public static void Register(Func<StateFlags> probe) => _probe = probe;

        public static GameState State
        {
            get
            {
                var flags = _probe != null ? _probe() : default(StateFlags);
                flags.Dropdown |= InputFocus.Held;
                return StateResolver.Resolve(flags);
            }
        }

        /// <summary>Hay un panel, un desplegable o una pantalla que se queda la entrada.</summary>
        public static bool Open => InputFocus.Active || StateTable.IsModal(State);

        /// <summary>Abierto, o cerrado hace muy poco: la entrada del mundo sigue bloqueada.</summary>
        public static bool Active => Open || Game.FrameCount - _lastOpenFrame < SettleFrames;

        public static bool Allows(ActionId action) => StateTable.Allows(State, action);

        /// <summary>Una vez por fotograma, al principio: anota si hubo modal.</summary>
        public static void Frame()
        {
            if (Open) _lastOpenFrame = Game.FrameCount;
        }

        /// <summary>Cada fotograma con modal activo: el juego no recibe ninguna acción (los menús leen con IS_DISABLED_*).</summary>
        public static void Block()
        {
            if (Active) Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
        }
    }
}
