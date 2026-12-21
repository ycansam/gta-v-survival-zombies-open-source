using System.Drawing;
using GTA;
using GTA.UI;

namespace UltimoRefugio.Ui
{
    /// <summary>Indicador pequeño en la esquina superior derecha: «Guardando…» y «Guardado» con desvanecimiento.</summary>
    internal static class SaveIndicator
    {
        private const int SavingMs = 400, FadeMs = 2000;
        private static int _since;

        /// <summary>Se llama al guardar.</summary>
        public static void Show() => _since = Game.GameTime == 0 ? 1 : Game.GameTime;

        public static void Draw()
        {
            if (_since == 0) return;
            int age = Game.GameTime - _since;
            if (age < 0 || age > FadeMs) { _since = 0; return; }
            bool saving = age < SavingMs;
            int alpha = saving ? 255 : (int)(255 * (1f - (age - SavingMs) / (float)(FadeMs - SavingMs)));
            if (alpha <= 0) return;
            float x = 1280f - 190f, y = 22f;
            UiKit.Rect(x, y, 170f, 34f, Color.FromArgb(alpha * 215 / 255, 16, 19, 25));
            UiKit.Rect(x, y + 32f, 170f, 2f, Color.FromArgb(alpha, UiTheme.Accent));
            UiKit.Sprite("save", x + 8f, y + 5f, 24f, 24f, Color.FromArgb(alpha, saving ? UiTheme.Accent : UiTheme.Good));
            UiKit.Text(saving ? "Guardando…" : "Guardado", x + 40f, y + 8f, 0.34f, Color.FromArgb(alpha, UiTheme.Text));
        }
    }
}
