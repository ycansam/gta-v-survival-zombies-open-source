using System;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Ui
{
    /// <summary>
    /// Punto único de «hay una interfaz modal abierta»: la entrada es del elemento superior (desplegable, después panel, después juego).
    /// <see cref="Open"/> dice si hay un desplegable con foco o un panel abierto (el sondeo lo registra el script con <see cref="Register"/>);
    /// <see cref="Active"/> añade unos fotogramas tras cerrarse, para que la pulsación que cerró no dispare otra acción.
    /// Con Active no actúan teclas ni mando del mundo, ni avisos flotantes, ni mantener, ni la tira de controles.
    /// </summary>
    internal static class UiModal
    {
        private const int SettleFrames = 6;
        private static Func<bool> _probe;
        private static int _lastOpenFrame = -100;

        public static void Register(Func<bool> panelOpen) => _probe = panelOpen;

        /// <summary>Hay un panel o un desplegable abierto ahora mismo.</summary>
        public static bool Open => InputFocus.Active || (_probe != null && _probe());

        /// <summary>Abierto, o cerrado hace muy poco: la entrada del mundo sigue bloqueada.</summary>
        public static bool Active => Open || Game.FrameCount - _lastOpenFrame < SettleFrames;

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
