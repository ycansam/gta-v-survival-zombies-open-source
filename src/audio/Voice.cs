using NAudio.Wave;

namespace UltimoRefugio.Audio
{
    /// <summary>Una grabación sonando, con tono y volumen por canal ajustables en vivo.</summary>
    internal sealed class Voice : ISampleProvider
    {
        private readonly float[] _samples;
        private readonly float _pitch;
        private double _position;

        public Voice(float[] samples, float pitch)
        {
            _samples = samples;
            _pitch = pitch;
        }

        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
        public float Left { get; set; }
        public float Right { get; set; }
        public bool Done { get; private set; }

        public void Stop() => Done = true;

        public int Read(float[] buffer, int offset, int count)
        {
            int written = 0;
            while (!Done && written + 1 < count)
            {
                int index = (int)_position;
                if (index >= _samples.Length)
                {
                    Done = true;
                    break;
                }
                buffer[offset + written++] = _samples[index] * Left;
                buffer[offset + written++] = _samples[index] * Right;
                _position += _pitch;
            }
            return written;
        }
    }
}
