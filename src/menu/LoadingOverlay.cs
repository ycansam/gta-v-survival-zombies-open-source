using GTA;

namespace UltimoRefugio.Menus
{
    /// <summary>
    /// Pinta la pantalla de carga desde su propio hilo: mientras el juego carga, el del mod se detiene a
    /// esperar modelos, y los fotogramas sin pintar se veían como un parpadeo.
    /// </summary>
    public sealed class LoadingOverlay : Script
    {
        private static bool _visible;
        private static float _progress;
        private static int _zombies;
        private readonly LoadingScreen _screen = new LoadingScreen();

        public LoadingOverlay()
        {
            Tick += (s, e) =>
            {
                if (_visible) _screen.Draw(_progress, _zombies);
            };
        }

        internal static void Show(float progress, int zombies)
        {
            _progress = progress;
            _zombies = zombies;
            _visible = true;
        }

        internal static void Hide() => _visible = false;
    }
}
