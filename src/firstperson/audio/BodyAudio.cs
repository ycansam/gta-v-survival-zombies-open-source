using System;
using System.IO;
using GTA;
using UltimoRefugio.Audio;
using UltimoRefugio.Diagnostics;

namespace UltimoRefugio.FirstPerson
{
    /// <summary>Respiración, latido y roce de la mochila. Los pasos, las armas y las puertas ya los pone el juego.</summary>
    internal sealed class BodyAudio
    {
        private Mixer _mixer;
        private bool _failed;
        private int _nextBreath, _nextBeat;
        private bool _inhale;
        private readonly Random _random = new Random();

        public void Update(BodyState body, FirstPersonSettings settings, bool step)
        {
            if (settings.Sound <= 0f || !Ensure()) return;
            int now = Game.GameTime;
            float effort = Math.Max(body.Exertion, body.Injured ? 0.5f : 0f);
            if (effort > 0.25f && !body.Aiming && now >= _nextBreath)
            {
                _inhale = !_inhale;
                _nextBreath = now + (int)(1400f - 700f * effort) + _random.Next(body.Injured ? 350 : 80);
                Play(_inhale ? "breath-in" : "breath-out", settings.Sound * settings.Breath * effort);
            }
            if (body.Health < 0.3f && now >= _nextBeat)
            {
                _nextBeat = now + 500 + (int)(1500f * body.Health);
                Play("heartbeat", settings.Sound * settings.Injury * (1f - body.Health * 2f));
            }
            if (step && body.Load > 0.3f && body.Gait != Gait.Crouch)
                Play("rustle", settings.Sound * 0.4f * body.Load);
        }

        public void Stop()
        {
            _mixer?.Dispose();
            _mixer = null;
        }

        private bool Ensure()
        {
            if (_mixer != null) return true;
            if (_failed || Switches.Folder == null) return false;
            try { _mixer = new Mixer(Path.Combine(Switches.Folder, "body")); }
            // Sin dispositivo de audio se juega igual, sin estos sonidos.
            catch (Exception error) when (!(error is System.Threading.ThreadAbortException))
            {
                StuckLog.Trace("sonidos del cuerpo: " + error.Message);
                _failed = true;
            }
            return _mixer != null;
        }

        private void Play(string name, float volume)
        {
            int clip = _mixer.IndexOf(name);
            if (clip < 0 || volume <= 0f) return;
            volume = Math.Min(1f, volume);
            _mixer.Play(clip, 0.95f + (float)_random.NextDouble() * 0.1f, volume, volume);
        }
    }
}
