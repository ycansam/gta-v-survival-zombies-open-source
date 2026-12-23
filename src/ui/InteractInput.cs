using GTA;
using UltimoRefugio.Config;

namespace UltimoRefugio.Ui
{
    /// <summary>«Actuar» con la tecla o el botón configurados, para lo que lo lee cada fotograma (nido, campaña, salida).</summary>
    internal static class InteractInput
    {
        private static bool _was, _now;

        public static bool Held => Game.LastInputMethod == InputMethod.GamePad
            ? Game.IsControlPressed(Controls.PadInteract) : Game.IsKeyPressed(Controls.Interact);

        public static bool JustPressed => _now && !_was;

        /// <summary>Una vez por fotograma.</summary>
        public static void Frame()
        {
            _was = _now;
            _now = Held;
        }
    }
}
