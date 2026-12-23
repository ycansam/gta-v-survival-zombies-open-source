using System;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using UltimoRefugio.Audio;

namespace UltimoRefugio.Campaign.Stage
{
    /// <summary>
    /// Voces, efectos y música de escena. Las voces son opcionales: <c>voces/&lt;id de frase&gt;.wav</c>; sin fichero
    /// quedan solo los subtítulos. Los ladridos y gritos de ambiente usan el habla del propio juego.
    /// </summary>
    internal sealed class CampaignSound : IDisposable
    {
        private readonly Mixer _mixer;
        private readonly Soundtrack _ambient;
        private readonly string _voices, _music, _sounds;
        private AudioFileReader _voice, _track;
        private ISampleProvider _voiceInput, _trackInput;

        public CampaignSound(Mixer mixer, Soundtrack ambient, string folder)
        {
            _mixer = mixer;
            _ambient = ambient;
            _voices = Path.Combine(folder, "voces");
            _music = Path.Combine(folder, "music");
            _sounds = folder;
        }

        /// <summary>Suena música de escena: el ambiente debe callar.</summary>
        public bool Playing => _track != null;

        public void Voice(string lineId)
        {
            Stop(ref _voice, ref _voiceInput);
            Start(Path.Combine(_voices, lineId + ".wav"), 0.9f, out _voice, out _voiceInput);
        }

        public void Music(Mood mood)
        {
            Stop(ref _track, ref _trackInput);
            string name = mood == Mood.Calm ? "settlement" : mood == Mood.Tension ? "corridors" : mood == Mood.Horror ? "bleeding"
                : mood == Mood.Sad ? "lost" : mood == Mood.Hope ? "hope" : mood == Mood.Credits ? "gather" : null;
            if (name == null || !Directory.Exists(_music)) return;
            var files = Directory.GetFiles(_music, name + ".*");
            if (files.Length == 0) return;
            _ambient.Hush();
            Start(files[0], 0.14f, out _track, out _trackInput);
        }

        public void Cue(Cue cue, Vector3 at)
        {
            switch (cue)
            {
                case Campaign.Cue.Bark: Bark(at); break;
                case Campaign.Cue.Zombies: Groan(); break;
                case Campaign.Cue.Scream: Scream(at); break;
                case Campaign.Cue.Gunshots:
                    for (int i = 0; i < 3; i++) { Frontend("Bed", "WastedSounds"); Script.Wait(90); }
                    Function.Call(Hash.SHOOT_SINGLE_BULLET_BETWEEN_COORDS, at.X, at.Y, at.Z + 12f, at.X, at.Y + 6f, at.Z + 14f,
                        0, true, Game.GenerateHash("WEAPON_PISTOL"), 0, true, false, 100f);
                    break;
                case Campaign.Cue.Impact: Frontend("ScreenFlash", "WastedSounds"); break;
                case Campaign.Cue.Heartbeat: Frontend("TIMER_STOP", "HUD_MINI_GAME_SOUNDSET"); break;
                case Campaign.Cue.Static: Frontend("Text_Arrive_Tone", "Phone_SoundSet_Default"); break;
                case Campaign.Cue.Alarm: Frontend("Beep_Red", "DLC_HEIST_HACKING_SNAKE_SOUNDS"); break;
                case Campaign.Cue.Siren: Frontend("5_SEC_WARNING", "HUD_MINI_GAME_SOUNDSET"); break;
                case Campaign.Cue.Helicopter:
                case Campaign.Cue.Engine:
                case Campaign.Cue.Radio: Frontend("CONFIRM_BEEP", "HUD_MINI_GAME_SOUNDSET"); break;
            }
        }

        public void Dispose()
        {
            Stop(ref _voice, ref _voiceInput);
            Stop(ref _track, ref _trackInput);
        }

        // Los gemidos propios del mod.
        private void Groan()
        {
            string path = Path.Combine(_sounds, "zombie-" + Spawning.Spawn.Next(1, 25) + ".wav");
            Stop(ref _voice, ref _voiceInput);
            Start(path, 0.8f, out _voice, out _voiceInput);
        }

        // Grita otro: el jugador tiene el dolor silenciado.
        private void Scream(Vector3 at)
        {
            var player = Game.Player.Character;
            var other = World.GetNearbyPeds(at, 60f).Where(p => p.Exists() && !p.IsDead && p.IsHuman && p != player)
                .OrderBy(p => p.Position.DistanceTo(at)).FirstOrDefault();
            if (other == null) { Groan(); return; }
            Function.Call(Hash.STOP_PED_SPEAKING, other, false);
            Function.Call(Hash.DISABLE_PED_PAIN_AUDIO, other, false);
            Function.Call(Hash.PLAY_PAIN, other, 8, 0, 0);
        }

        private static void Frontend(string name, string set) => Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, name, set, true);

        private static void Bark(Vector3 at)
        {
            var dog = World.GetClosestPed(at, 60f, new Model("a_c_rottweiler"));
            if (dog != null) Function.Call(Hash.PLAY_ANIMAL_VOCALIZATION, dog, 3, "BARK");
        }

        private void Start(string path, float volume, out AudioFileReader reader, out ISampleProvider input)
        {
            reader = null;
            input = null;
            if (!File.Exists(path)) return;
            // Un archivo ilegible no puede tumbar la escena.
            try
            {
                reader = new AudioFileReader(path) { Volume = volume };
                ISampleProvider source = reader;
                if (source.WaveFormat.Channels == 1) source = new MonoToStereoSampleProvider(source);
                if (source.WaveFormat.SampleRate != 44100) source = new WdlResamplingSampleProvider(source, 44100);
                input = source;
                _mixer.Add(source);
            }
            catch (Exception) { reader?.Dispose(); reader = null; }
        }

        private void Stop(ref AudioFileReader reader, ref ISampleProvider input)
        {
            if (input != null) _mixer.Remove(input);
            reader?.Dispose();
            reader = null;
            input = null;
        }
    }
}
