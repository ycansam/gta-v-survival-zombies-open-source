using System;
using GTA;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Menus;

namespace UltimoRefugio.Scenario
{
    /// <summary>Mantiene la pantalla de carga hasta que los alrededores del jugador están listos.</summary>
    internal sealed class LoadingGate
    {
        private const int MinMs = 4000, MaxMs = 25000, StableMs = 1500, GroundMs = 2000, StallMs = 3000;
        private const float Radius = 500f;

        private int _started, _stableSince, _zombies, _grewAt;
        private float _progress;

        public bool Loading => _started != 0;

        /// <summary>GameTime en que acabó la última pantalla de carga (0 = ninguna).</summary>
        public int EndedAt { get; private set; }

        /// <summary>Recién movido el jugador, el suelo aún no está: lo creado caería desde arriba.</summary>
        public bool GroundReady => !Loading || Game.GameTime - _started > GroundMs
            && Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, Game.Player.Character);

        public void Begin()
        {
            _started = _grewAt = Game.GameTime;
            _stableSince = _zombies = 0;
            _progress = 0f;
            Screen.FadeOut(300);
            LoadingOverlay.Show(0f, 0);
            var at = Game.Player.Character.Position;
            Function.Call(Hash.NEW_LOAD_SCENE_START_SPHERE, at.X, at.Y, at.Z, Radius, 0);
        }

        /// <summary>Se llama cada fotograma. Verdadero cuando termina la carga.</summary>
        public bool Update(bool nearbyReady, int zombies, int target)
        {
            if (!Loading) return false;
            int now = Game.GameTime, elapsed = now - _started;
            if (zombies > _zombies) _grewAt = now;
            _zombies = zombies;
            bool map = !Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_ACTIVE)
                || Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_LOADED);
            // Casi todo el grupo inicial, o que ya no quepa más por aquí.
            bool horde = zombies >= target * 8 / 10 || now - _grewAt > StallMs;
            if (!(nearbyReady && map && horde && GroundReady)) _stableSince = 0;
            else if (_stableSince == 0) _stableSince = now;

            int done = (GroundReady ? 1 : 0) + (map ? 1 : 0) + (nearbyReady ? 1 : 0) + (horde ? 1 : 0);
            _progress = Math.Max(_progress, Math.Min(0.95f, done * 0.2f + elapsed / (float)MaxMs));
            LoadingOverlay.Show(_progress, zombies);

            bool stable = _stableSince != 0 && now - _stableSince > StableMs;
            if (elapsed < MaxMs && (elapsed < MinMs || !stable)) return false;
            Cancel(1200);
            return true;
        }

        public void Cancel(int fadeMs = 500)
        {
            if (!Loading) return;
            _started = 0;
            EndedAt = Game.GameTime;
            UltimoRefugio.Diagnostics.Breadcrumb.Step("carga: fin de pantalla, fundido de entrada");
            LoadingOverlay.Hide();
            Function.Call(Hash.NEW_LOAD_SCENE_STOP);
            Screen.FadeIn(fadeMs);
        }
    }
}
