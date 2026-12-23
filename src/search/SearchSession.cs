using System;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Search
{
    /// <summary>La búsqueda en curso: tiempo, animación, ruido, interrupciones y barra de progreso.</summary>
    internal sealed class SearchSession
    {
        private const string Dict = "mini@repair";
        private static readonly string[] Clips = { "fixing_a_player", "fixing_a_ped" };
        private const int CancelControl = 177, MoveX = 30, MoveY = 31, GraceMs = 500;

        private readonly Action<Vector3, float> _noise;
        private SearchRequest _request;
        private int _startedAt, _endAt, _health, _clip, _checkAt;
        private bool _playing;

        public SearchSession(Action<Vector3, float> noise) => _noise = noise;

        /// <summary>Se ha terminado una búsqueda y ya se ha repartido lo encontrado.</summary>
        public event Action Completed;

        public bool Working => _request != null;

        public float Progress => !Working ? 0f
            : Math.Max(0f, Math.Min(1f, (Game.GameTime - _startedAt) / (float)Math.Max(1, _endAt - _startedAt)));

        public void Begin(Ped player, SearchRequest request)
        {
            if (Working) return;
            var (ms, noise) = SearchSettings.Of(request.Kind);
            _request = request;
            _startedAt = Game.GameTime;
            _endAt = _startedAt + ms;
            _health = player.Health;
            _playing = false;
            _clip = 0;
            _checkAt = 0;
            var to = request.At - player.Position;
            if (to.Length() > 0.3f) player.Heading = (float)(Math.Atan2(-to.X, to.Y) * 180.0 / Math.PI);
            Function.Call(Hash.REQUEST_ANIM_DICT, Dict);
            _noise(request.At, noise);
            Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "TIMER_STOP", "HUD_MINI_GAME_SOUNDSET", true);
        }

        public void Cancel(Ped player, string reason = null)
        {
            if (!Working) return;
            Stop(player);
            if (reason != null) Notification.Show(reason);
        }

        public void Update(Ped player)
        {
            if (!Working) return;
            if (player.IsDead || player.IsInVehicle() || player.IsRagdoll) { Cancel(player); return; }
            if (player.Health < _health) { Cancel(player, "Te han herido: dejas de buscar."); return; }
            if (!_request.Valid()) { Cancel(player, "Ya no puedes registrar eso."); return; }
            if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, CancelControl) || Moving()) { Cancel(player); return; }
            Animate(player);
            if (Game.GameTime < _endAt) { Draw(); return; }
            var done = _request.Done;
            Stop(player);
            Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "CONFIRM_BEEP", "HUD_MINI_GAME_SOUNDSET", true);
            done();
            Completed?.Invoke();
        }

        private bool Moving() => Game.GameTime - _startedAt > GraceMs
            && (Math.Abs(Function.Call<float>(Hash.GET_CONTROL_NORMAL, 0, MoveX)) > 0.5f
                || Math.Abs(Function.Call<float>(Hash.GET_CONTROL_NORMAL, 0, MoveY)) > 0.5f);

        // Si el primer clip no suena, se prueba el otro una vez.
        private void Animate(Ped player)
        {
            if (!_playing)
            {
                if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, Dict)) return;
                Play(player);
            }
            else if (_clip == 0 && Game.GameTime >= _checkAt
                && !Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, player, Dict, Clips[0], 3))
            {
                _clip = 1;
                Play(player);
            }
        }

        private void Play(Ped player)
        {
            Function.Call(Hash.TASK_PLAY_ANIM, player, Dict, Clips[_clip], 8f, -8f, -1, 1, 0f, false, false, false);
            _playing = true;
            _checkAt = Game.GameTime + 400;
        }

        private void Draw()
        {
            float left = Math.Max(0, _endAt - Game.GameTime) / 1000f;
            UiKit.Text($"{_request.Title}  ·  {left:0.0} s", 640f, 576f, 0.32f, Color.White, Alignment.Center);
            UiKit.Bar(540f, 602f, 200f, 8f, Progress, Color.FromArgb(230, 200, 190, 160));
        }

        private void Stop(Ped player)
        {
            _request = null;
            if (_playing) player.Task.ClearAnimation(Dict, Clips[_clip]);
            Function.Call(Hash.REMOVE_ANIM_DICT, Dict);
        }
    }
}
