using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Ui
{
    /// <summary>
    /// Pila de foco de la interfaz: el último que la toma es el único que lee la entrada. Mientras hay foco (y unos fotogramas
    /// después de soltarlo, para que la pulsación que cerró no dispare otra cosa) las acciones del mundo y de otros menús no actúan.
    /// Con el interruptor desplegable_al_frente=0 no hay foco.
    /// </summary>
    internal static class InputFocus
    {
        private const int SettleFrames = 6;
        private static readonly List<object> Stack = new List<object>();
        private static int _releasedFrame = -100;

        private static bool Enabled => Diagnostics.Switches.On("desplegable_al_frente");

        /// <summary>Hay alguien con el foco o acaba de soltarlo: nada más debe reaccionar a la entrada.</summary>
        public static bool Active => Enabled && (Stack.Count > 0 || Game.FrameCount - _releasedFrame < SettleFrames);

        /// <summary>Hay alguien con el foco ahora mismo.</summary>
        public static bool Held => Enabled && Stack.Count > 0;

        /// <summary>Al parar o recargar: el foco es estático y no puede sobrevivir a quien lo tenía.</summary>
        public static void Reset()
        {
            Stack.Clear();
            _releasedFrame = -100;
            UiKit.Occluder = System.Drawing.RectangleF.Empty;
        }

        public static bool Has(object owner) => Stack.Count > 0 && Stack[Stack.Count - 1] == owner;

        public static void Push(object owner)
        {
            if (!Stack.Contains(owner)) Stack.Add(owner);
        }

        public static void Pop(object owner)
        {
            if (!Stack.Remove(owner)) return;
            _releasedFrame = Game.FrameCount;
        }

        /// <summary>Quien tiene el foco lo llama cada fotograma: bloquea la entrada del juego (disparar, saltar, etc.).</summary>
        public static void BlockGame()
        {
            if (Enabled) Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
        }
    }
}
