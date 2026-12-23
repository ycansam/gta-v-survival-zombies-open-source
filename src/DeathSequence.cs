using System.Diagnostics;
using GTA;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio
{
    /// <summary>La pantalla de muerte: cámara lenta, desaturado, rótulo y fundido a negro. Un paso por fotograma.</summary>
    internal sealed class DeathSequence
    {
        private const int BannerAt = 1200, FadeAt = 5000, FadeMs = 900, GiveUpAt = 8000;
        private const float Slow = 0.25f;
        private const string Effect = "DeathFailOut";

        // Reloj real: el del juego no sirve con la cámara lenta.
        private readonly Stopwatch _clock = new Stopwatch();
        private Scaleform _banner;
        private bool _bannerShown, _fading;

        public bool Active { get; private set; }

        public void Begin()
        {
            if (Active) return;
            Active = true;
            _bannerShown = _fading = false;
            _clock.Restart();
            var ped = Game.Player.Character;
            StuckLog.Trace($"muerte: empieza la pantalla (muerto={ped.IsDead} salud={ped.Health})");
            if (ped.IsAlive)
            {
                // El personaje propio no puede llegar a morir: invencible y con la salud llena mientras dura.
                ped.IsInvincible = true;
                ped.Health = ped.MaxHealth;
                Function.Call(Hash.SET_PED_TO_RAGDOLL, ped, 10000, 10000, 0, false, false, false);
            }
            _banner = new Scaleform("MP_BIG_MESSAGE_FREEMODE");
            Game.TimeScale = Slow;
            Function.Call(Hash.ANIMPOSTFX_PLAY, Effect, 0, false);
            Sound("Bed");
        }

        /// <returns>Verdadero cuando la pantalla ya está en negro y toca recargar.</returns>
        public bool Update()
        {
            if (!Active) return false;
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
            Game.TimeScale = Slow;
            var ped = Game.Player.Character;
            if (ped.IsAlive && !ped.IsInvincible) ped.IsInvincible = true;
            long at = _clock.ElapsedMilliseconds;
            if (at >= BannerAt && _banner.IsLoaded)
            {
                if (!_bannerShown)
                {
                    _bannerShown = true;
                    _banner.CallFunction("SHOW_SHARD_WASTED_MP_MESSAGE", "~r~HAS MUERTO", "");
                    Sound("TextHit");
                }
                _banner.Render2D();
            }
            if (at >= FadeAt && !_fading)
            {
                _fading = true;
                Screen.FadeOut(FadeMs);
            }
            if (!(_fading && Screen.IsFadedOut) && at < GiveUpAt) return false;
            End();
            return true;
        }

        /// <summary>Devuelve tiempo, imagen y vulnerabilidad; vale también para cortar a medias.</summary>
        public void End()
        {
            if (!Active) return;
            Active = false;
            _clock.Stop();
            Game.TimeScale = 1f;
            Function.Call(Hash.ANIMPOSTFX_STOP, Effect);
            Game.Player.Character.IsInvincible = false;
            _banner?.Dispose();
            _banner = null;
            StuckLog.Trace("muerte: termina la pantalla");
        }

        private static void Sound(string name) => Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, name, "WastedSounds", true);
    }
}
