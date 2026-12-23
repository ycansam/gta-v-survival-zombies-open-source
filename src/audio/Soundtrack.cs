using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GTA;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Audio
{
    /// <summary>
    /// Música según el sitio: cálida dentro de los campamentos; fuera, tensa, más floja y con largos
    /// silencios. Baja cuando hay pelea y cambia fundiendo.
    /// </summary>
    internal sealed class Soundtrack : IDisposable
    {
        private const float CampVolume = 0.09f, WildVolume = 0.055f, FightFactor = 0.4f, PerSecond = 0.035f;
        private const int FadeMs = 4000, QuietMs = 8000, ChangeMs = 2500;
        // Las tranquilas; el resto de la carpeta suena fuera.
        private static readonly string[] CampTracks = { "settlement", "caravan", "hope", "gather" };

        private readonly Mixer _mixer;
        private readonly Queue<string> _camp, _wild;
        private AudioFileReader _reader;
        private ISampleProvider _input;
        private bool _playingCamp;
        private int _next, _fightUntil, _last;
        private float _volume;

        public Soundtrack(Mixer mixer, string folder)
        {
            _mixer = mixer;
            var tracks = (Directory.Exists(folder) ? Directory.GetFiles(folder) : new string[0])
                .OrderBy(_ => Spawn.Next(0, 1000)).ToList();
            bool Calm(string path) => CampTracks.Contains(Path.GetFileNameWithoutExtension(path).ToLowerInvariant());
            _camp = new Queue<string>(tracks.Where(Calm));
            _wild = new Queue<string>(tracks.Where(t => !Calm(t)));
        }

        /// <summary>Se llama en cada fotograma.</summary>
        public void Update(bool inCamp, bool fighting)
        {
            int now = Game.GameTime;
            float seconds = Math.Min(0.2f, (now - _last) / 1000f);
            _last = now;
            if (fighting) _fightUntil = now + QuietMs;
            if (Off) { Hush(); _next = now; return; }

            if (_reader == null)
            {
                // Al llegar a un campamento no hay que esperar al silencio de fuera.
                if (inCamp && !_playingCamp) _next = Math.Min(_next, now + ChangeMs);
                if (now >= _next) Start(inCamp);
                return;
            }
            bool leaving = inCamp != _playingCamp;
            float target = leaving ? 0f
                : (_playingCamp ? CampVolume : WildVolume) * (now < _fightUntil ? FightFactor : 1f);
            float step = PerSecond * seconds;
            _volume = _volume < target ? Math.Min(target, _volume + step) : Math.Max(target, _volume - step);
            _reader.Volume = _volume;
            if (leaving && _volume <= 0.003f) End(ChangeMs);
            // Dentro casi se enlazan; fuera queda mucho rato sin nada.
            else if (_reader.Position >= _reader.Length)
                End(_playingCamp ? Spawn.Next(5000, 15000) : Spawn.Next(60000, 180000));
        }

        /// <summary>Calla el ambiente mientras suena otra cosa (una escena).</summary>
        public void Hush()
        {
            if (_reader != null) End(ChangeMs);
        }

        public void Dispose() => Stop();

        private static string OffMark => Path.Combine(Diagnostics.Switches.Folder, "musica-apagada.txt");
        private static bool? _off;

        /// <summary>Música de ambiente apagada por el jugador; se recuerda entre sesiones.</summary>
        public static bool Off => _off ?? (_off = File.Exists(OffMark)).Value;

        public static void Toggle()
        {
            _off = !Off;
            try
            {
                if (_off.Value) File.WriteAllText(OffMark, "Música de ambiente apagada. Se enciende con K.");
                else File.Delete(OffMark);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            UltimoRefugio.Ui.Notices.Status(_off.Value ? "Música ambiente apagada" : "Música ambiente encendida", 1500);
        }

        private void Start(bool inCamp)
        {
            var queue = inCamp ? _camp : _wild;
            _playingCamp = inCamp;
            if (queue.Count == 0) return;
            string path = queue.Dequeue();
            queue.Enqueue(path);
            // Una pista ilegible no puede tumbar el mod: se salta.
            try
            {
                _reader = new AudioFileReader(path);
                _volume = _reader.Volume = inCamp ? CampVolume : WildVolume;
                // El mezclador exige 44100 Hz estéreo.
                ISampleProvider source = _reader;
                if (source.WaveFormat.Channels == 1) source = new MonoToStereoSampleProvider(source);
                if (source.WaveFormat.SampleRate != 44100) source = new WdlResamplingSampleProvider(source, 44100);
                var fade = new FadeInOutSampleProvider(source, true);
                fade.BeginFadeIn(FadeMs);
                _input = fade;
                _mixer.Add(_input);
            }
            catch (Exception) { End(20000); }
        }

        private void End(int gapMs)
        {
            Stop();
            _next = Game.GameTime + gapMs;
        }

        private void Stop()
        {
            if (_reader == null) return;
            if (_input != null) _mixer.Remove(_input);
            _reader.Dispose();
            _reader = null;
            _input = null;
        }
    }
}
