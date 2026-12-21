using GTA;
using GTA.Native;
using GTA.UI;

namespace UltimoRefugio.Startup
{
    /// <summary>
    /// Tapa el arranque de GTA: pantalla en negro, jugador congelado, invisible e invulnerable y sin mando,
    /// y se reaplica cada fotograma por si el juego intenta aclarar la imagen por su cuenta.
    /// </summary>
    internal sealed class BootCover
    {
        public bool On { get; private set; }

        public void Hold()
        {
            var player = Game.Player.Character;
            if (!On)
            {
                On = true;
                Screen.FadeOut(0);
                Function.Call(Hash.SHUTDOWN_LOADING_SCREEN);
            }
            if (!Screen.IsFadedOut && !Screen.IsFadingOut) Screen.FadeOut(0);
            Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            if (!player.Exists()) return;
            if (player.IsVisible) player.IsVisible = false;
            if (!player.IsPositionFrozen) player.IsPositionFrozen = true;
            if (!player.IsInvincible) player.IsInvincible = true;
        }

        /// <summary>Devuelve al jugador; con <paramref name="fadeIn"/> también aclara la imagen (si no, queda en negro para la carga del mod).</summary>
        public void Release(bool fadeIn)
        {
            if (!On) return;
            On = false;
            var player = Game.Player.Character;
            if (player.Exists())
            {
                player.IsPositionFrozen = false;
                player.IsVisible = true;
                player.IsInvincible = false;
            }
            if (fadeIn) Screen.FadeIn(500);
        }
    }
}
