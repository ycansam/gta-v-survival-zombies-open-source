using System;
using System.IO;
using GTA;

namespace UltimoRefugio.Menus
{
    /// <summary>
    /// Lo que dura un solo fotograma (HUD, avisos, luces, tráfico a cero) va en su propio script: el del mod
    /// se detiene a esperar modelos, y esos fotogramas sin pintar se veían como un parpadeo.
    /// </summary>
    public sealed class FrameOverlay : Script
    {
        private static Action _frame;

        public FrameOverlay()
        {
            Tick += (s, e) =>
            {
                if (_frame == null || Game.IsLoading) return;
                try
                {
                    _frame();
                }
                catch (Exception error) when (!(error is System.Threading.ThreadAbortException))
                {
                    // Se apunta una vez y se deja de pintar hasta que el mod lo vuelva a pedir.
                    _frame = null;
                    File.AppendAllText(Path.Combine(BaseDirectory, "UltimoRefugio", "error.txt"),
                        $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} (dibujo)\n{error}\n\n");
                }
            };
        }

        internal static void Show(Action frame) => _frame = frame;

        internal static void Hide() => _frame = null;
    }
}
