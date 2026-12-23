using System.Drawing;
using GTA;
using GTA.Native;

namespace UltimoRefugio.Ui
{
    /// <summary>
    /// El ratón en la interfaz: con un modal abierto muestra el cursor del juego y lee su posición en el lienzo de 1280x720 de UiKit.
    /// Las zonas clicables preguntan con <see cref="Hover"/> (el cursor se ha movido encima: pasa el foco al ratón) y <see cref="Click"/>
    /// (clic izquierdo encima: cuenta como Aceptar para <see cref="JustPressed"/>); el clic derecho cuenta como Atrás.
    /// Una zona de un desplegable pasa <c>top</c>=true; el resto no recibe nada mientras hay foco de entrada o el cursor está bajo un desplegable.
    /// Fuera de modal, o con el interruptor raton_ui=0, no hace nada.
    /// </summary>
    internal static class Pointer
    {
        private const int CursorX = 239, CursorY = 240, CursorAccept = 237, CursorCancel = 238, ScrollUp = 241, ScrollDown = 242;
        private const float MoveThreshold = 1.5f;

        private static bool _shown, _consumed, _activated;
        private static PointF _last;

        public static bool Visible => _shown;
        public static PointF Position { get; private set; }
        public static bool Moved { get; private set; }
        public static bool LeftClicked { get; private set; }
        public static bool RightClicked { get; private set; }
        public static bool LeftHeld { get; private set; }

        /// <summary>Giro de la rueda este fotograma: -1 arriba, 1 abajo, 0 nada.</summary>
        public static int Wheel { get; private set; }

        /// <summary>Una vez por fotograma, tras <see cref="UiModal.Frame"/>. <paramref name="allowed"/> es falso en la pantalla de carga.</summary>
        public static void Frame(bool allowed)
        {
            _consumed = _activated = false;
            Moved = LeftClicked = RightClicked = LeftHeld = false;
            Wheel = 0;
            bool show = allowed && UiModal.Open && Diagnostics.Switches.On("raton_ui")
                && Game.LastInputMethod == InputMethod.MouseAndKeyboard;
            if (!show) { _shown = false; return; }
            Function.Call(Hash.SET_MOUSE_CURSOR_THIS_FRAME);
            Function.Call(Hash.SET_MOUSE_CURSOR_STYLE, 1);
            var now = new PointF(UiKit.Canvas.DesignX(Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, CursorX) * 1280f),
                UiKit.Canvas.DesignY(Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, CursorY) * 720f));
            // Al aparecer no cuenta como movimiento: no pisa la selección con la que se abrió el panel.
            Moved = _shown && (System.Math.Abs(now.X - _last.X) > MoveThreshold || System.Math.Abs(now.Y - _last.Y) > MoveThreshold);
            _last = Position = now;
            // El fotograma en que aparece no acepta clics: el de la tecla o el botón que abrió el panel.
            if (_shown)
            {
                LeftClicked = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, CursorAccept);
                RightClicked = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, CursorCancel);
                LeftHeld = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, CursorAccept);
                Wheel = Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, ScrollUp) ? -1
                    : Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, ScrollDown) ? 1 : 0;
            }
            _shown = true;
        }

        /// <summary>El cursor está dentro del rectángulo y esa zona puede recibirlo.</summary>
        public static bool Over(float x, float y, float w, float h, bool top = false)
        {
            if (!_shown) return false;
            if (!top && (InputFocus.Active || !UiKit.Occluder.IsEmpty && UiKit.Occluder.Contains(Position))) return false;
            return Position.X >= x && Position.X < x + w && Position.Y >= y && Position.Y < y + h;
        }

        /// <summary>El ratón se ha movido encima: la zona toma el foco.</summary>
        public static bool Hover(float x, float y, float w, float h, bool top = false) => Moved && Over(x, y, w, h, top);

        public static bool Hover(RectangleF r, bool top = false) => Hover(r.X, r.Y, r.Width, r.Height, top);

        /// <summary>Clic izquierdo dentro de la zona (solo una zona por clic): hace que <see cref="JustPressed"/> de Aceptar valga verdadero.</summary>
        public static bool Click(float x, float y, float w, float h, bool top = false)
        {
            if (!LeftClicked || _consumed || !Over(x, y, w, h, top)) return false;
            _consumed = _activated = true;
            return true;
        }

        public static bool Click(RectangleF r, bool top = false) => Click(r.X, r.Y, r.Width, r.Height, top);

        /// <summary>Clic en un botón propio (filtro, orden): se consume sin contar como Aceptar.</summary>
        public static bool Tap(float x, float y, float w, float h)
        {
            if (!LeftClicked || _consumed || !Over(x, y, w, h)) return false;
            _consumed = true;
            return true;
        }

        /// <summary>Clic izquierdo en cualquier sitio sin zona que lo reclame (p. ej. «cualquier clic vuelve»).</summary>
        public static bool ClickAnywhere()
        {
            if (!LeftClicked || _consumed || InputFocus.Active) return false;
            _consumed = true;
            return true;
        }

        /// <summary>Como <see cref="ClickAnywhere"/> pero para quien tiene el foco (el desplegable).</summary>
        public static bool ClickAnywhereTop()
        {
            if (!LeftClicked || _consumed) return false;
            _consumed = true;
            return true;
        }

        /// <summary>Clic derecho: Atrás. Un desplegable con foco lo consume antes que el resto.</summary>
        public static bool Back => RightClicked && !_consumed;

        /// <summary>Mantener el botón izquierdo sobre la zona (confirmaciones de mantener).</summary>
        public static bool HeldOver(float x, float y, float w, float h) => LeftHeld && Over(x, y, w, h);

        /// <summary>Lo que cada menú usa en lugar de IS_DISABLED_CONTROL_JUST_PRESSED: la pulsación real o la del ratón equivalente.</summary>
        public static bool JustPressed(GTA.Control control)
        {
            if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)control)) return true;
            if (!_shown) return false;
            if (control == GTA.Control.FrontendAccept) return _activated;
            if (control == GTA.Control.FrontendCancel) return RightClicked;
            return false;
        }
    }
}
