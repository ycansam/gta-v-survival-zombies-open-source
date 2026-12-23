using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Ui;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>Lo que la campaña pinta: fundido propio, bandas de cine, título, objetivo, aviso de acción y marcador.</summary>
    internal sealed class CampaignScreen
    {
        private float _alpha, _target, _speed;
        private int _last;
        private string _title, _subtitle;
        private int _titleUntil, _promptAt;
        private string _prompt;
        private Vector3 _promptPosition;
        private Blip _blip;
        private Vector3 _blipAt;
        private List<string> _lines = new List<string>();
        private int _linesUntil;
        private const int LineChars = 72;

        public bool InScene;
        public string Objective;

        public bool Dark => _alpha > 0.98f;

        public void Black(bool black, int ms)
        {
            _target = black ? 1f : 0f;
            _speed = ms <= 0 ? 1000f : 1000f / ms;
            if (ms <= 0) _alpha = _target;
        }

        public void Title(string title, string subtitle, float seconds)
        {
            _title = title;
            _subtitle = subtitle;
            _titleUntil = Game.GameTime + (int)(seconds * 1000f);
        }

        /// <summary>Subtítulo propio: el del juego queda tapado por las bandas y el fundido.</summary>
        public void Subtitle(string speaker, string text, float seconds)
        {
            _lines = Wrap(speaker + ": " + text);
            _linesUntil = Game.GameTime + (int)(seconds * 1000f);
        }

        public void ClearSubtitle() => _linesUntil = 0;

        private static List<string> Wrap(string text)
        {
            var lines = new List<string>();
            var line = "";
            foreach (var word in text.Split(' '))
            {
                if (line.Length > 0 && line.Length + word.Length + 1 > LineChars) { lines.Add(line); line = ""; }
                line = line.Length == 0 ? word : line + " " + word;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }

        /// <summary>Se pide cada fotograma mientras la acción está al alcance.</summary>
        public void Prompt(string text, Vector3 at)
        {
            _prompt = text;
            _promptPosition = at;
            _promptAt = Game.GameTime;
        }

        public void Marker(Vector3? at)
        {
            if (!at.HasValue) { _blip?.Delete(); _blip = null; return; }
            if (_blip != null && _blip.Exists())
            {
                if (_blipAt.DistanceTo(at.Value) < 1f) return;
                _blip.Position = at.Value;
                _blipAt = at.Value;
                return;
            }
            _blip = World.CreateBlip(at.Value);
            _blip.Color = BlipColor.Yellow;
            _blip.Name = "Campaña";
            _blip.ShowRoute = true;
            _blipAt = at.Value;
        }

        public void Draw(Ped player)
        {
            int now = Game.GameTime;
            float seconds = Math.Min(0.1f, Math.Max(0, now - _last) / 1000f);
            _last = now;
            _alpha = _alpha < _target ? Math.Min(_target, _alpha + _speed * seconds) : Math.Max(_target, _alpha - _speed * seconds);
            if (InScene || _alpha > 0.5f) Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
            if (_alpha > 0.01f) UiKit.Rect(-20f, -20f, 1320f, 760f, Color.FromArgb((int)(_alpha * 255f), 0, 0, 0));
            if (InScene)
            {
                UiKit.Rect(0f, 0f, 1280f, 80f, Color.Black);
                UiKit.Rect(0f, 640f, 1280f, 80f, Color.Black);
                UiKit.Text("Mantén Intro / A para saltar", 1260f, 690f, 0.3f, Color.FromArgb(150, 255, 255, 255), Alignment.Right);
            }
            if (now < _titleUntil)
            {
                UiKit.Text(_title, 640f, 300f, 1.1f, Color.White, Alignment.Center, true);
                UiKit.Text(_subtitle, 640f, 378f, 0.5f, Color.LightGray, Alignment.Center);
            }
            if (now < _linesUntil)
                for (int i = 0; i < _lines.Count; i++)
                    UiKit.Text(_lines[i], 640f, 622f - (_lines.Count - i) * 30f, 0.45f, Color.White, Alignment.Center);
            if (InScene || _alpha > 0.5f) return;
            if (!string.IsNullOrEmpty(Objective) && !UiModal.Active)
            {
                UiKit.Text("OBJETIVO", 24f, 120f, 0.32f, UiTheme.Accent, Alignment.Left, true);
                UiKit.Text(Objective, 24f, 140f, 0.42f, Color.White);
            }
            if (now - _promptAt < 100) WorldPrompt.Show(_prompt, _promptPosition);
            // Columna de luz sobre el sitio cuando ya está a la vista.
            if (_blip != null && player.Position.DistanceTo(_blipAt) < 80f)
                Function.Call(Hash.DRAW_MARKER, 1, _blipAt.X, _blipAt.Y, _blipAt.Z - 1f, 0f, 0f, 0f, 0f, 0f, 0f,
                    1.2f, 1.2f, 0.6f, 255, 200, 40, 110, false, false, 2, false, 0, 0, false);
        }

        public void Clear()
        {
            Marker(null);
            InScene = false;
            Objective = null;
            _alpha = _target = 0f;
            _titleUntil = 0;
            _linesUntil = 0;
        }
    }
}
