using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Config;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Search
{
    /// <summary>La búsqueda en curso: tiempo, animación, interrupciones y barra de progreso.</summary>
    internal sealed class SearchSession : Actions.ILongAction
    {
        private const string Dict = "mini@repair";
        private static readonly string[] Clips = { "fixing_a_player", "fixing_a_ped" };
        private const int CancelControl = 177, MoveX = 30, MoveY = 31, GraceMs = 500;

        private SearchRequest _request;
        private int _startedAt, _endAt, _health, _clip, _checkAt;
        private bool _playing;

        /// <summary>Se ha terminado una búsqueda y ya se ha repartido lo encontrado.</summary>
        public event Action Completed;

        public bool Working => _request != null;

        public float Progress => !Working ? 0f
            : Math.Max(0f, Math.Min(1f, (Game.GameTime - _startedAt) / (float)Math.Max(1, _endAt - _startedAt)));

        public void Begin(Ped player, SearchRequest request)
        {
            if (Working) return;
            int ms = request.HoldMs > 0 ? request.HoldMs : SearchSettings.Ms(request.Kind);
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
        }

        public void Cancel(Ped player, string reason = null)
        {
            if (!Working) return;
            Stop(player);
            if (reason != null) Notices.Warn(reason);
        }

        public void Abort() => Cancel(Game.Player.Character);

        public void Update(Ped player)
        {
            if (!Working) return;
            if (player.IsDead || player.IsInVehicle() || player.IsRagdoll) { Cancel(player); return; }
            if (player.Health < _health) { Cancel(player, "Te han herido: dejas de buscar."); return; }
            if (_request.Held != null && !_request.Held()) { Cancel(player); return; }
            if (!_request.Valid()) { Cancel(player, "Ya no puedes registrar eso."); return; }
            if (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, 0, CancelControl) || Moving()) { Cancel(player); return; }
            // Sin espera no hay animación ni barra: se entrega en el fotograma siguiente a la pulsación.
            if (Game.GameTime < _endAt) { Animate(player); Draw(); return; }
            var done = _request.Done;
            Stop(player);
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

        private void Draw() => ActionBar.Draw(_request.Title, Math.Max(0, _endAt - Game.GameTime) / 1000f, Progress);

        private void Stop(Ped player)
        {
            _request = null;
            if (_playing) player.Task.ClearAnimation(Dict, Clips[_clip]);
            Function.Call(Hash.REMOVE_ANIM_DICT, Dict);
        }
    }
}
