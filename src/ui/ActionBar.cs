using System.Drawing;
using GTA.UI;

namespace UltimoRefugio.Ui
{
    /// <summary>La barra común de las acciones con duración: qué se hace, cuánto falta, avance y cómo cancelar.</summary>
    internal static class ActionBar
    {
        private const float X = 500f, Y = 566f, W = 280f, H = 58f;

        public static void Draw(string title, float secondsLeft, float progress, string hint = null)
        {
            UiKit.Rect(X, Y, W, H, UiTheme.Panel);
            UiKit.Rect(X, Y, 3f, H, UiTheme.Accent);
            UiKit.Text(title, X + 14f, Y + 6f, 0.34f, UiTheme.Text);
            UiKit.Text($"{secondsLeft:0.0} s", X + W - 12f, Y + 6f, 0.34f, UiTheme.Accent, Alignment.Right);
            UiKit.Bar(X + 14f, Y + 30f, W - 26f, 8f, progress, UiTheme.Accent);
            UiKit.Text(hint ?? $"{InputGlyphs.Cancel} o {InputGlyphs.Interact}: cancelar", X + 14f, Y + 39f, 0.25f, UiTheme.Muted);
        }
    }
}
