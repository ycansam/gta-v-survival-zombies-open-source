using System;
using System.IO;
using System.Linq;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace UltimoRefugio.Audio
{
    /// <summary>Carga las grabaciones y mezcla las voces en la salida de audio.</summary>
    internal sealed class Mixer : IDisposable
    {
        private readonly float[][] _bank;
        private readonly string[] _names;
        private readonly MixingSampleProvider _mix;
        private readonly WaveOutEvent _output;

        public Mixer(string folder)
        {
            var files = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.wav") : new string[0];
            _names = files.Select(Path.GetFileNameWithoutExtension).ToArray();
            _bank = files.Select(Load).ToArray();
            _mix = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(44100, 2)) { ReadFully = true };
            _output = new WaveOutEvent { DesiredLatency = 150 };
            _output.Init(_mix);
            _output.Play();
        }

        public int Clips => _bank.Length;

        /// <summary>Posición de la grabación llamada así (sin extensión), o -1.</summary>
        public int IndexOf(string name) => Array.IndexOf(_names, name);

        /// <summary>El volumen se fija antes de sonar para que no empiece a tope.</summary>
        public Voice Play(int clip, float pitch, float left, float right)
        {
            var voice = new Voice(_bank[clip], pitch) { Left = left, Right = right };
            _mix.AddMixerInput(voice);
            return voice;
        }

        public void Add(ISampleProvider input) => _mix.AddMixerInput(input);

        public void Remove(ISampleProvider input) => _mix.RemoveMixerInput(input);

        public void Dispose() => _output.Dispose();

        private static float[] Load(string path)
        {
            using (var reader = new AudioFileReader(path))
            {
                var samples = new float[reader.Length / sizeof(float)];
                int read = reader.Read(samples, 0, samples.Length);
                Array.Resize(ref samples, read);
                return samples;
            }
        }
    }
}
